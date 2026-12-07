using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using caduun_hotel.Data;
using caduun_hotel.Models;
using caduun_hotel.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

var connectionString = ConnectionStringHelper.ResolvePostgresConnectionString(builder.Configuration);
var startupState = new DatabaseStartupState();
startupState.SetHostFromConnectionString(connectionString);
builder.Services.AddSingleton(startupState);

builder.Services.AddDbContext<ApplicationDbContext>((sp, options) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var cs = ConnectionStringHelper.ResolvePostgresConnectionString(config);
    options.UseNpgsql(cs, npgsql =>
        npgsql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorCodesToAdd: null));
});

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddScoped<HotelSettingsService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (string.IsNullOrWhiteSpace(port))
{
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapGet("/health", () => Results.Ok(new
{
    status = startupState.IsReady ? "healthy" : "degraded",
    databaseReady = startupState.IsReady,
    service = "caduun_hotel",
    timestampUtc = DateTime.UtcNow
})).AllowAnonymous();

if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        if (!startupState.IsReady &&
            !context.Request.Path.StartsWithSegments("/health") &&
            !context.Request.Path.StartsWithSegments("/dev/retry-db") &&
            !context.Request.Path.StartsWithSegments("/dev/save-db"))
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.ContentType = "text/html; charset=utf-8";
            var encodedHost = WebUtility.HtmlEncode(startupState.HostInfo);
            var encodedError = WebUtility.HtmlEncode(startupState.ErrorMessage ?? "Unknown database error.");
            await context.Response.WriteAsync($$"""
                <!DOCTYPE html>
                <html lang="en">
                <head>
                    <meta charset="utf-8" />
                    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                    <title>Database Connection Required - caduun_hotel</title>
                    <style>
                        body { background:#09172b; color:#f1f5f9; font-family:system-ui,-apple-system,sans-serif; margin:0; padding:2rem; display:flex; justify-content:center; }
                        .card { max-width:740px; width:100%; background:#0e2240; border:1px solid #294e85; border-radius:12px; padding:2rem; }
                        h2 { margin-top:0; color:#38bdf8; }
                        pre { background:#06101f; border:1px solid #1d3963; padding:1rem; border-radius:8px; overflow-x:auto; color:#fca5a5; white-space:pre-wrap; }
                        code { color:#7dd3fc; }
                        input[type=text] { width:100%; box-sizing:border-box; padding:0.7rem 0.9rem; border-radius:8px; border:1px solid #294e85; background:#06101f; color:#f8fafc; margin:0.5rem 0 1rem; font-family:monospace; font-size:0.88rem; }
                        .actions { display:flex; gap:0.75rem; flex-wrap:wrap; margin-top:0.5rem; }
                        .btn { background:#2563eb; color:#fff; border:none; padding:0.65rem 1.25rem; border-radius:8px; cursor:pointer; font-weight:600; text-decoration:none; display:inline-block; }
                        .btn-secondary { background:#1e3a5f; color:#e2e8f0; }
                    </style>
                </head>
                <body>
                    <div class="card">
                        <h2>Supabase PostgreSQL Connection Error</h2>
                        <p>The <strong>caduun_hotel</strong> server started, but connecting to PostgreSQL failed during startup migration.</p>
                        <p><strong>Target:</strong> <code>{{encodedHost}}</code></p>
                        <pre>{{encodedError}}</pre>
                        <p><strong>How to fix:</strong></p>
                        <ol>
                            <li>Open your active project in Supabase (your <code>caduun_hotel</code> tab) &rarr; click <strong>Connect</strong> &rarr; select <strong>Session pooler</strong> (IPv4 compatible, port <code>5432</code>).</li>
                            <li>Copy the full URI (<code>postgresql://postgres....</code>) or ADO.NET connection string and paste it below.</li>
                            <li>If the project was paused in Supabase, restore/resume it first.</li>
                        </ol>
                        <form method="post" action="/dev/save-db">
                            <label for="cs"><strong>Paste Supabase Session Pooler URI or Connection String:</strong></label>
                            <input id="cs" name="connectionString" type="text" placeholder="postgresql://postgres.YOUR_PROJECT_REF:YOUR_PASSWORD@aws-0-eu-west-1.pooler.supabase.com:5432/postgres" required />
                            <div class="actions">
                                <button class="btn" type="submit">Save &amp; Connect</button>
                            </div>
                        </form>
                        <form method="post" action="/dev/retry-db" style="margin-top:0.75rem;">
                            <button class="btn btn-secondary" type="submit">Retry Current appsettings.Development.json</button>
                        </form>
                    </div>
                </body>
                </html>
                """);
            return;
        }
        await next();
    });

    app.MapPost("/dev/save-db", async (HttpRequest request, IWebHostEnvironment env, IServiceProvider services, IConfiguration config, ILoggerFactory lf) =>
    {
        var form = await request.ReadFormAsync();
        var rawInput = form["connectionString"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            startupState.ErrorMessage = "Connection string cannot be empty.";
            return Results.Redirect("/");
        }

        var devFile = Path.Combine(env.ContentRootPath, "appsettings.Development.json");
        JsonObject rootObj;
        if (File.Exists(devFile))
        {
            rootObj = JsonNode.Parse(await File.ReadAllTextAsync(devFile))?.AsObject() ?? new JsonObject();
        }
        else
        {
            rootObj = new JsonObject();
        }

        var connStrings = rootObj["ConnectionStrings"]?.AsObject() ?? new JsonObject();
        connStrings["DefaultConnection"] = rawInput;
        rootObj["ConnectionStrings"] = connStrings;
        await File.WriteAllTextAsync(devFile, rootObj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

        if (config is IConfigurationRoot configRoot)
        {
            configRoot.Reload();
        }

        var resolved = ConnectionStringHelper.ResolvePostgresConnectionString(config);
        startupState.SetHostFromConnectionString(resolved);
        var log = lf.CreateLogger("Startup");
        try
        {
            await DbInitializer.InitializeAsync(services, log);
            startupState.IsReady = true;
            startupState.ErrorMessage = null;
        }
        catch (Exception ex)
        {
            startupState.IsReady = false;
            startupState.ErrorMessage = ex.InnerException != null ? $"{ex.Message} ({ex.InnerException.Message})" : ex.Message;
        }
        return Results.Redirect("/");
    }).AllowAnonymous();

    app.MapPost("/dev/retry-db", async (IServiceProvider services, IConfiguration config, ILoggerFactory lf) =>
    {
        var log = lf.CreateLogger("Startup");
        if (config is IConfigurationRoot configRoot)
        {
            configRoot.Reload();
        }
        startupState.SetHostFromConnectionString(ConnectionStringHelper.ResolvePostgresConnectionString(config));
        try
        {
            await DbInitializer.InitializeAsync(services, log);
            startupState.IsReady = true;
            startupState.ErrorMessage = null;
            return Results.Redirect("/");
        }
        catch (Exception ex)
        {
            startupState.IsReady = false;
            startupState.ErrorMessage = ex.InnerException != null ? $"{ex.Message} ({ex.InnerException.Message})" : ex.Message;
            return Results.Redirect("/");
        }
    }).AllowAnonymous();
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
if (connectionString.Contains("YOUR_PROJECT_REF", StringComparison.OrdinalIgnoreCase) ||
    connectionString.Contains("YOUR_SUPABASE_PASSWORD", StringComparison.OrdinalIgnoreCase))
{
    startupState.IsReady = false;
    startupState.ErrorMessage = "Placeholder Supabase connection string detected in appsettings.json.";
    logger.LogWarning(
        "Supabase PostgreSQL connection string is still using placeholder values. " +
        "Update ConnectionStrings:DefaultConnection or set DATABASE_URL before running migrations.");
}
else
{
    try
    {
        await DbInitializer.InitializeAsync(app.Services, logger);
        startupState.IsReady = true;
    }
    catch (Exception ex)
    {
        startupState.IsReady = false;
        startupState.ErrorMessage = ex.InnerException != null ? $"{ex.Message} ({ex.InnerException.Message})" : ex.Message;
        if (!app.Environment.IsDevelopment())
        {
            throw;
        }
    }
}

app.Run();
