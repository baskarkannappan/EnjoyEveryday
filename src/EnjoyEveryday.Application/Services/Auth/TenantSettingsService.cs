using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using EnjoyEveryday.Domain.Repositories;
using EnjoyEveryday.Shared.Tenancy;

namespace EnjoyEveryday.Application.Services;

public record TenantAiSettingsDto(string? ApiKey, string Provider);
public record AiConnectivityTestResult(bool Success, string Message);

public class TenantSettingsService
{
    private readonly ITenantSettingsRepository _repository;
    private readonly IAesEncryptionService _encryptionService;
    private readonly IHttpClientFactory? _httpClientFactory;
    private readonly IUserContext? _userContext;

    public TenantSettingsService(
        ITenantSettingsRepository repository,
        IAesEncryptionService encryptionService,
        IHttpClientFactory? httpClientFactory = null,
        IUserContext? userContext = null)
    {
        _repository = repository;
        _encryptionService = encryptionService;
        _httpClientFactory = httpClientFactory;
        _userContext = userContext;
    }

    public async Task<string?> GetAiApiKeyAsync(Guid tenantId)
    {
        var settings = await GetAiSettingsAsync(tenantId);
        return settings.ApiKey;
    }

    public async Task SetAiApiKeyAsync(Guid tenantId, string apiKey)
    {
        await SetAiSettingsAsync(tenantId, apiKey, "GoogleGemini");
    }

    public async Task<TenantAiSettingsDto> GetAiSettingsAsync(Guid tenantId)
    {
        if (_userContext?.OrganizationId is Guid orgId && orgId != Guid.Empty)
        {
            var orgSettings = await GetOrganizationAiSettingsAsync(orgId);
            if (!string.IsNullOrEmpty(orgSettings.ApiKey) || orgId != tenantId)
            {
                return orgSettings;
            }
        }

        var (encrypted, provider) = await _repository.GetAiSettingsAsync(tenantId);
        var decrypted = string.IsNullOrEmpty(encrypted) ? null : _encryptionService.Decrypt(encrypted);
        return new TenantAiSettingsDto(decrypted, !string.IsNullOrWhiteSpace(provider) ? provider : "GoogleGemini");
    }

    public async Task SetAiSettingsAsync(Guid tenantId, string apiKey, string provider)
    {
        var encrypted = _encryptionService.Encrypt(apiKey);
        await _repository.SetAiSettingsAsync(tenantId, encrypted, !string.IsNullOrWhiteSpace(provider) ? provider : "GoogleGemini");
    }

    public async Task<TenantAiSettingsDto> GetOrganizationAiSettingsAsync(Guid organizationId)
    {
        if (organizationId == Guid.Empty)
        {
            return new TenantAiSettingsDto(null, "GoogleGemini");
        }

        var (encrypted, provider) = await _repository.GetOrganizationAiSettingsAsync(organizationId);
        var decrypted = string.IsNullOrEmpty(encrypted) ? null : _encryptionService.Decrypt(encrypted);
        return new TenantAiSettingsDto(decrypted, !string.IsNullOrWhiteSpace(provider) ? provider : "GoogleGemini");
    }

    public async Task SetOrganizationAiSettingsAsync(Guid organizationId, string apiKey, string provider)
    {
        if (organizationId == Guid.Empty)
        {
            throw new InvalidOperationException("Active organization context is required to save AI settings.");
        }

        var encrypted = _encryptionService.Encrypt(apiKey);
        await _repository.SetOrganizationAiSettingsAsync(organizationId, encrypted, !string.IsNullOrWhiteSpace(provider) ? provider : "GoogleGemini");
    }

    public async Task<AiConnectivityTestResult> TestAiConnectivityAsync(string provider, string? apiKey, CancellationToken ct = default)
    {
        var trimmedKey = apiKey?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedKey))
        {
            return new AiConnectivityTestResult(false, "Please enter an API key before testing connectivity.");
        }

        using var client = _httpClientFactory?.CreateClient() ?? new HttpClient();
        client.Timeout = TimeSpan.FromSeconds(15);

        try
        {
            using var request = BuildConnectivityProbe(provider, trimmedKey);
            using var response = await client.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var label = provider switch
                {
                    "OpenAI" => "OpenAI",
                    "Anthropic" => "Anthropic Claude",
                    _ => "Google Gemini"
                };
                return new AiConnectivityTestResult(true, $"{label} connectivity verified successfully.");
            }

            var status = (int)response.StatusCode;
            return status is 400 or 401 or 403
                ? new AiConnectivityTestResult(false, $"Connectivity failed (HTTP {status}): Invalid or unauthorized API key.")
                : new AiConnectivityTestResult(false, $"Connectivity failed (HTTP {status}: {response.ReasonPhrase}).");
        }
        catch (TaskCanceledException)
        {
            return new AiConnectivityTestResult(false, "Connectivity test timed out. Please try again.");
        }
        catch (Exception ex)
        {
            return new AiConnectivityTestResult(false, $"Connectivity failed: {ex.Message}");
        }
    }

    private static HttpRequestMessage BuildConnectivityProbe(string provider, string apiKey)
    {
        if (string.Equals(provider, "OpenAI", StringComparison.OrdinalIgnoreCase))
        {
            var req = new HttpRequestMessage(HttpMethod.Get, "https://api.openai.com/v1/models");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            return req;
        }

        if (string.Equals(provider, "Anthropic", StringComparison.OrdinalIgnoreCase))
        {
            var req = new HttpRequestMessage(HttpMethod.Get, "https://api.anthropic.com/v1/models");
            req.Headers.Add("x-api-key", apiKey);
            req.Headers.Add("anthropic-version", "2023-06-01");
            return req;
        }

        return new HttpRequestMessage(
            HttpMethod.Get,
            $"https://generativelanguage.googleapis.com/v1beta/models?key={Uri.EscapeDataString(apiKey)}");
    }
}
