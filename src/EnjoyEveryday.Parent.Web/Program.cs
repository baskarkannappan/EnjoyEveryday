using EnjoyEveryday.Application;
using EnjoyEveryday.Infrastructure;
using EnjoyEveryday.Infrastructure.Data;
using EnjoyEveryday.Shared.Data;
using EnjoyEveryday.Parent.Web.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using EnjoyEveryday.UI.Shared;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Enforce INR currency and formatting application-wide
var inrCulture = new System.Globalization.CultureInfo("en-IN");
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = inrCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = inrCulture;

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options => options.DetailedErrors = builder.Environment.IsDevelopment())
    .AddHubOptions(options => options.MaximumReceiveMessageSize = 10 * 1024 * 1024);
builder.Services.AddFluentUIComponents();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var path = ctx.Request.Path.Value ?? string.Empty;
        if (HttpMethods.IsPost(ctx.Request.Method) &&
            (path.StartsWith("/auth/", StringComparison.OrdinalIgnoreCase) ||
             path.StartsWith("/login", StringComparison.OrdinalIgnoreCase) ||
             path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)))
        {
            var key = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
        }
        return RateLimitPartition.GetNoLimiter("unlimited");
    });
});

var dpKeysPath = builder.Configuration["DataProtection:KeysPath"]
    ?? Environment.GetEnvironmentVariable("DATA_PROTECTION_KEYS_PATH")
    ?? Path.Combine(builder.Environment.ContentRootPath, ".dataprotection-keys");
Directory.CreateDirectory(dpKeysPath);
builder.Services.AddDataProtection()
    .SetApplicationName("EnjoyEveryday")
    .PersistKeysToFileSystem(new DirectoryInfo(dpKeysPath));
builder.Services.AddScoped<EnjoyEveryday.Parent.Web.Services.ParentSessionState>();
builder.Services.AddScoped<EnjoyEveryday.Parent.Web.Services.ParentLocalizationService>();
builder.Services.AddSingleton<EnjoyEveryday.Parent.Web.Services.ParentRealtimeNotificationCenter>();

// Enable Brotli & Gzip Response Compression for fast asset transfers
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
    {
        "image/svg+xml",
        "application/javascript",
        "text/css"
    });
});

builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => 
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/auth/logout";
        options.AccessDeniedPath = "/auth/access-denied";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() 
            ? CookieSecurePolicy.SameAsRequest 
            : CookieSecurePolicy.Always;
    })
    .AddGoogle(options =>
    {
        var clientId = builder.Configuration["Authentication:Google:ClientId"] 
                    ?? builder.Configuration["Google:ClientId"]
                    ?? Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID");
        var clientSecret = builder.Configuration["Authentication:Google:ClientSecret"] 
                        ?? builder.Configuration["Google:ClientSecret"]
                        ?? Environment.GetEnvironmentVariable("GOOGLE_CLIENT_SECRET");

        options.ClientId = !string.IsNullOrWhiteSpace(clientId) ? clientId : "mock-client-id";
        options.ClientSecret = !string.IsNullOrWhiteSpace(clientSecret) ? clientSecret : "mock-client-secret";
        options.SignInScheme = Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme;
        options.SaveTokens = true;
    });

builder.Services.AddAuthorization();

// Application and Infrastructure services
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddEnjoyEverydayUiShared();

var app = builder.Build();

// Run database migrations on startup (development only)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var migrationRunner = scope.ServiceProvider.GetRequiredService<SqlMigrationRunner>();
    var migrationsPath = Path.Combine(app.Environment.ContentRootPath, "..", "..", "database", "migrations");
    try
    {
        await migrationRunner.RunMigrationsAsync(migrationsPath);
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "Database migration failed — app will continue. Ensure PostgreSQL is running.");
    }
}

// Configure the HTTP request pipeline.
app.UseForwardedHeaders();
app.UseAppObservability();
app.UseResponseCompression();

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

    var path = context.Request.Path.Value ?? "";
    if (path.StartsWith("/_content/") || path.StartsWith("/css/") || path.StartsWith("/js/") || path.EndsWith(".css") || path.EndsWith(".js") || path.EndsWith(".woff2"))
    {
        context.Response.Headers["Cache-Control"] = "public, max-age=31536000, immutable";
    }
    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(inrCulture),
    SupportedCultures = new[] { inrCulture },
    SupportedUICultures = new[] { inrCulture }
});

app.UseAntiforgery();

app.MapStaticAssets();
app.MapAppHealthChecks();
EnjoyEveryday.Parent.Web.Endpoints.AuthEndpoints.MapAuthEndpoints(app);
EnjoyEveryday.Infrastructure.Endpoints.MediaEndpoints.MapMediaEndpoints(app);

app.MapGet("/.well-known/assetlinks.json", (IConfiguration config) =>
{
    var packageName = config["TWA:AndroidPackageName"] ?? "com.enjoyeveryday.parent";
    var fingerprints = (config["TWA:Sha256Fingerprints"] ?? string.Empty)
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    var target = new Dictionary<string, object>
    {
        ["namespace"] = "android_app",
        ["package_name"] = packageName,
        ["sha256_cert_fingerprints"] = fingerprints
    };

    return Results.Json(new[]
    {
        new
        {
            relation = new[] { "delegate_permission/common.handle_all_urls" },
            target
        }
    });
}).AllowAnonymous();

app.MapPost("/api/realtime/educator-message", async (
    EnjoyEveryday.Application.Services.ParentMessageNotification notification,
    EnjoyEveryday.Parent.Web.Services.ParentRealtimeNotificationCenter notificationCenter,
    ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("ParentRealtimeEndpoint");
    logger.LogInformation("Real-time educator message received for child {ChildId}", notification.ChildId);
    await notificationCenter.BroadcastEducatorMessageAsync(notification);
    return Results.Ok(new { success = true, timestamp = DateTimeOffset.UtcNow });
}).DisableAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
