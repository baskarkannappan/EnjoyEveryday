using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using EnjoyEveryday.Domain.Entities.Security;
using EnjoyEveryday.Domain.Repositories;
using EnjoyEveryday.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace EnjoyEveryday.Api.Controllers.Agent;

public record CreateWebhookSubscriptionRequest(
    string Name,
    string WebhookUrl,
    List<string>? SubscribedEvents = null);

public record WebhookSubscriptionCreatedResponse(
    Guid Id,
    string Name,
    string WebhookUrl,
    string SecretKey,
    List<string> SubscribedEvents,
    bool IsActive,
    DateTime CreatedAt);

public record WebhookSubscriptionDto(
    Guid Id,
    string Name,
    string WebhookUrl,
    List<string> SubscribedEvents,
    bool IsActive,
    DateTime? LastTriggeredAt,
    int FailureCount,
    DateTime CreatedAt);

[ApiController]
[Route("api/v1/agent/webhooks")]
[Authorize(Roles = "PlatformAdmin,Superadmin,OrganizationOwner,OrganizationAdmin,BranchAdmin")]
public class WebhooksController : ControllerBase
{
    private readonly IAgentWebhookRepository _webhookRepo;
    private readonly IWebHostEnvironment _env;

    public WebhooksController(IAgentWebhookRepository webhookRepo, IWebHostEnvironment env)
    {
        _webhookRepo = webhookRepo ?? throw new ArgumentNullException(nameof(webhookRepo));
        _env = env ?? throw new ArgumentNullException(nameof(env));
    }

    private bool TryGetCallerIdentity(out Guid tenantId, out Guid userId)
    {
        tenantId = Guid.Empty;
        userId = Guid.Empty;
        var tenantStr = User.FindFirstValue("TenantId") ?? User.FindFirstValue("tenant_id");
        var userStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(tenantStr, out tenantId) && tenantId != Guid.Empty
            && Guid.TryParse(userStr, out userId) && userId != Guid.Empty;
    }

    private async Task<bool> IsSafeWebhookUriAsync(Uri uri, CancellationToken ct)
    {
        if (!_env.IsDevelopment() && uri.Scheme != Uri.UriSchemeHttps)
            return false;

        if (uri.IsLoopback || string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase))
            return false;

        try
        {
            var addresses = await Dns.GetHostAddressesAsync(uri.DnsSafeHost, ct);
            if (addresses.Length == 0) return false;

            foreach (var ip in addresses)
            {
                if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any))
                    return false;

                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    var bytes = ip.GetAddressBytes();
                    // 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16, 169.254.0.0/16 (link-local/cloud metadata), 127.0.0.0/8
                    if (bytes[0] == 10 || bytes[0] == 127 ||
                        (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                        (bytes[0] == 192 && bytes[1] == 168) ||
                        (bytes[0] == 169 && bytes[1] == 254))
                    {
                        return false;
                    }
                }
                else if (ip.AddressFamily == AddressFamily.InterNetworkV6)
                {
                    if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal)
                        return false;
                }
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<WebhookSubscriptionDto>>> GetSubscriptions(CancellationToken cancellationToken)
    {
        if (!TryGetCallerIdentity(out var tenantId, out _)) return Unauthorized();
        var subscriptions = await _webhookRepo.GetTenantSubscriptionsAsync(tenantId, cancellationToken);

        var result = new List<WebhookSubscriptionDto>();
        foreach (var s in subscriptions)
        {
            result.Add(new WebhookSubscriptionDto(
                s.Id,
                s.Name,
                s.WebhookUrl,
                s.SubscribedEvents,
                s.IsActive,
                s.LastTriggeredAt,
                s.FailureCount,
                s.CreatedAt));
        }

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<WebhookSubscriptionCreatedResponse>> RegisterSubscription(
        [FromBody] CreateWebhookSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.WebhookUrl))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Validation Error",
                Detail = "Name and WebhookUrl are required."
            });
        }

        if (!Uri.TryCreate(request.WebhookUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Validation Error",
                Detail = "WebhookUrl must be a valid HTTP or HTTPS absolute URL."
            });
        }

        if (!await IsSafeWebhookUriAsync(uri, cancellationToken))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Webhook Target",
                Detail = "WebhookUrl must target a public HTTPS endpoint (private, loopback, and metadata addresses are blocked)."
            });
        }

        if (!TryGetCallerIdentity(out var tenantId, out var userId)) return Unauthorized();

        // Generate 32 bytes cryptographically secure hex secret key
        var secretBytes = new byte[32];
        RandomNumberGenerator.Fill(secretBytes);
        var secretKey = Convert.ToHexString(secretBytes).ToLowerInvariant();

        var events = request.SubscribedEvents != null && request.SubscribedEvents.Count > 0
            ? request.SubscribedEvents
            : new List<string> { "classroom.message.sent", "attendance.recorded" };

        var subscription = new AgentWebhookSubscription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            Name = request.Name.Trim(),
            WebhookUrl = request.WebhookUrl.Trim(),
            SecretKey = secretKey,
            SubscribedEvents = events,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var id = await _webhookRepo.CreateSubscriptionAsync(subscription, cancellationToken);

        return Ok(new WebhookSubscriptionCreatedResponse(
            id,
            subscription.Name,
            subscription.WebhookUrl,
            subscription.SecretKey,
            subscription.SubscribedEvents,
            subscription.IsActive,
            subscription.CreatedAt));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteSubscription(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCallerIdentity(out var tenantId, out _)) return Unauthorized();
        var deleted = await _webhookRepo.DeleteSubscriptionAsync(tenantId, id, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
