using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using EnjoyEveryday.Api.Authentication;
using EnjoyEveryday.Domain.Entities.Security;
using EnjoyEveryday.Domain.Repositories;
using EnjoyEveryday.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnjoyEveryday.Api.Controllers.Security;

public record CreateAgentTokenRequest(
    string TokenName,
    int? ExpiresInDays = 90,
    List<string>? CustomScopes = null);

public record AgentTokenCreatedResponse(
    Guid Id,
    string TokenName,
    string TokenPrefix,
    string RawToken,
    string Role,
    List<string> Scopes,
    DateTime? ExpiresAt,
    DateTime CreatedAt);

public record AgentTokenSummaryDto(
    Guid Id,
    string TokenName,
    string TokenPrefix,
    string Role,
    List<string> Scopes,
    bool IsRevoked,
    DateTime? ExpiresAt,
    DateTime? LastUsedAt,
    DateTime CreatedAt);

[ApiController]
[Route("api/v1/agent-tokens")]
[Authorize]
public class AgentTokensController : ControllerBase
{
    private readonly IAgentTokenRepository _tokenRepo;

    public AgentTokensController(IAgentTokenRepository tokenRepo)
    {
        _tokenRepo = tokenRepo ?? throw new ArgumentNullException(nameof(tokenRepo));
    }

    private bool TryGetCallerIdentity(out Guid tenantId, out Guid userId, out string role)
    {
        tenantId = Guid.Empty;
        userId = Guid.Empty;
        role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var tenantStr = User.FindFirstValue("TenantId") ?? User.FindFirstValue("tenant_id");
        var userStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrWhiteSpace(role)
            && Guid.TryParse(tenantStr, out tenantId) && tenantId != Guid.Empty
            && Guid.TryParse(userStr, out userId) && userId != Guid.Empty;
    }

    [HttpPost]
    public async Task<ActionResult<AgentTokenCreatedResponse>> CreateToken(
        [FromBody] CreateAgentTokenRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TokenName))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Validation Error",
                Detail = "TokenName is required."
            });
        }

        if (!TryGetCallerIdentity(out var tenantId, out var userId, out var role))
        {
            return Unauthorized();
        }

        // Generate 32 bytes cryptographically secure random token
        var randomBytes = new byte[32];
        RandomNumberGenerator.Fill(randomBytes);
        var base64Random = Convert.ToBase64String(randomBytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');

        var rawToken = $"{AgentAuthenticationDefaults.TokenPrefix}{base64Random}";
        var tokenPrefix = $"{rawToken[..Math.Min(14, rawToken.Length)]}...";
        var tokenHash = AgentTokenAuthenticationHandler.HashToken(rawToken);

        var allowedScopes = AgentTokenScopes.GetDefaultScopesForRole(role);
        List<string> scopes;
        if (request.CustomScopes != null && request.CustomScopes.Count > 0)
        {
            var unauthorizedScopes = request.CustomScopes
                .Where(s => !allowedScopes.Contains(s, StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (unauthorizedScopes.Count > 0)
            {
                return Forbid();
            }
            scopes = request.CustomScopes;
        }
        else
        {
            scopes = allowedScopes;
        }

        DateTime? expiresAt = request.ExpiresInDays.HasValue && request.ExpiresInDays.Value > 0
            ? DateTime.UtcNow.AddDays(request.ExpiresInDays.Value)
            : null;

        var token = new AgentAccessToken
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            TokenName = request.TokenName.Trim(),
            TokenPrefix = tokenPrefix,
            TokenHash = tokenHash,
            Role = role,
            Scopes = scopes,
            ExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var createdId = await _tokenRepo.CreateTokenAsync(token, cancellationToken);

        return Ok(new AgentTokenCreatedResponse(
            createdId,
            token.TokenName,
            token.TokenPrefix,
            rawToken,
            token.Role,
            token.Scopes,
            token.ExpiresAt,
            token.CreatedAt));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AgentTokenSummaryDto>>> GetUserTokens(CancellationToken cancellationToken)
    {
        if (!TryGetCallerIdentity(out var tenantId, out var userId, out _)) return Unauthorized();
        var tokens = await _tokenRepo.GetUserTokensAsync(tenantId, userId, cancellationToken);

        var result = new List<AgentTokenSummaryDto>();
        foreach (var t in tokens)
        {
            result.Add(new AgentTokenSummaryDto(
                t.Id,
                t.TokenName,
                t.TokenPrefix,
                t.Role,
                t.Scopes,
                t.IsRevoked,
                t.ExpiresAt,
                t.LastUsedAt,
                t.CreatedAt));
        }

        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> RevokeToken(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCallerIdentity(out var tenantId, out var userId, out _)) return Unauthorized();
        var revoked = await _tokenRepo.RevokeTokenAsync(tenantId, id, userId, cancellationToken);
        if (!revoked)
        {
            return NotFound();
        }
        return NoContent();
    }
}
