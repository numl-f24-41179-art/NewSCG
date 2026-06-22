using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using NewSCG.AI.Config;
using NewSCG.Data;
using NewSCG.Models;
using NewSCG.Repositories;
using NewSCG.Services;
using NewSCG.Services.AI;
using Serilog;
using Serilog.Events;

// ════════════════════════════════════════════════════════════════════════════
//  BOOTSTRAP LOGGER
//  Captures any startup errors before the full logger is configured.
// ════════════════════════════════════════════════════════════════════════════
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting NewSCG application...");

    var builder = WebApplication.CreateBuilder(args);

    // ════════════════════════════════════════════════════════════════════════
    //  SERILOG — FULL LOGGER
    // ════════════════════════════════════════════════════════════════════════
    builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .MinimumLevel.Override(
                "Microsoft.AspNetCore",
                LogEventLevel.Warning)
            .MinimumLevel.Override(
                "Microsoft.EntityFrameworkCore.Database.Command",
                LogEventLevel.Warning)
            .WriteTo.Console()
            .WriteTo.File(
                path: "Logs/newscg-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                outputTemplate:
                    "{Timestamp:yyyy-MM-dd HH:mm:ss} " +
                    "[{Level:u3}] {Message:lj}" +
                    "{NewLine}{Exception}"
            );
    });

    // ════════════════════════════════════════════════════════════════════════
    //  DATABASE — ENTITY FRAMEWORK CORE
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
    {
        options.UseSqlServer(
            builder.Configuration
                   .GetConnectionString("DefaultConnection"),
            sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null
                );
            }
        );

        if (builder.Environment.IsDevelopment())
        {
            options.EnableSensitiveDataLogging();
            options.EnableDetailedErrors();
        }
    });

    // ════════════════════════════════════════════════════════════════════════
    //  ASP.NET CORE IDENTITY
    // ════════════════════════════════════════════════════════════════════════
    builder.Services
        .AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            // ── Password Policy ──────────────────────────────────────
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredUniqueChars = 4;

            // ── Lockout Policy ───────────────────────────────────────
            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            // ── User Policy ──────────────────────────────────────────
            options.User.RequireUniqueEmail = true;

            // ── Sign-In Policy ───────────────────────────────────────
            options.SignIn.RequireConfirmedAccount = false;
            options.SignIn.RequireConfirmedEmail = false;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

    // ════════════════════════════════════════════════════════════════════════
    //  AUTHENTICATION COOKIE
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Name = "NewSCG.Auth";

        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

    // ════════════════════════════════════════════════════════════════════════
    //  AUTHORIZATION POLICIES
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("AdminOnly", policy =>
            policy.RequireRole("Admin"));

        options.AddPolicy("AuthenticatedUser", policy =>
            policy.RequireAuthenticatedUser());
    });

    // ════════════════════════════════════════════════════════════════════════
    //  REPOSITORIES — Data Access Layer
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.AddScoped<ICropRepository, CropRepository>();
    builder.Services.AddScoped<IDiseaseRepository, DiseaseRepository>();

    // ════════════════════════════════════════════════════════════════════════
    //  SERVICES — Business Logic Layer
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.AddScoped<IDiseaseService, DiseaseService>();
    builder.Services.AddScoped<IImageRecognitionService,
                               ImageRecognitionService>();

    // ════════════════════════════════════════════════════════════════════════
    //  AI SETTINGS — Strongly Typed Configuration
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.Configure<AISettings>(
        builder.Configuration.GetSection("AISettings"));

    // ════════════════════════════════════════════════════════════════════════
    //  AI SERVICE LAYER
    //  Singleton : ONNX model loaded once, reused across all requests.
    //  Scoped    : Preprocessing + inference are per-request.
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.AddSingleton<IAIModelService, AIModelService>();
    builder.Services.AddScoped<IImagePreprocessingService,
                               ImagePreprocessingService>();
    builder.Services.AddScoped<IInferenceService, InferenceService>();

    // ════════════════════════════════════════════════════════════════════════
    //  HTTP CLIENT — For optional Python API bridge
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.AddHttpClient("PythonAPI", client =>
    {
        var pythonApiUrl =
            builder.Configuration["AISettings:PythonApiUrl"]
            ?? "http://localhost:5001";

        client.BaseAddress = new Uri(pythonApiUrl);
        client.Timeout = TimeSpan.FromSeconds(30);
    });

    // ════════════════════════════════════════════════════════════════════════
    //  MVC + RAZOR VIEWS
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.AddControllersWithViews(options =>
    {
        options.Filters.Add(
            new Microsoft.AspNetCore.Mvc
                .AutoValidateAntiforgeryTokenAttribute());
    });

    // ════════════════════════════════════════════════════════════════════════
    //  FILE UPLOAD SIZE LIMIT — 10 MB max
    // ════════════════════════════════════════════════════════════════════════

    builder.Services.Configure<FormOptions>(options =>
    {
        options.MultipartBodyLengthLimit = 10L * 1024 * 1024; // 10 MB
    });

    builder.Services.Configure<KestrelServerOptions>(options =>
    {
        options.Limits.MaxRequestBodySize = 10L * 1024 * 1024; // 10 MB
    });

    // ════════════════════════════════════════════════════════════════════════
    //  SESSION
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.AddSession(options =>
    {
        options.IdleTimeout = TimeSpan.FromMinutes(30);
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.Name = "NewSCG.Session";
    });

    // ════════════════════════════════════════════════════════════════════════
    //  MEMORY CACHE
    // ════════════════════════════════════════════════════════════════════════
    builder.Services.AddMemoryCache();

    // ════════════════════════════════════════════════════════════════════════
    //  BUILD THE APPLICATION
    // ════════════════════════════════════════════════════════════════════════
    var app = builder.Build();

    // ════════════════════════════════════════════════════════════════════════
    //  DATABASE MIGRATION & SEED ON STARTUP
    // ════════════════════════════════════════════════════════════════════════
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;

        try
        {
            var dbContext = services
                .GetRequiredService<ApplicationDbContext>();
            var userManager = services
                .GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = services
                .GetRequiredService<RoleManager<IdentityRole>>();

            // Apply any pending migrations automatically
            await dbContext.Database.MigrateAsync();

            // Seed roles, admin user, crops and diseases
            await DbInitializer.SeedAsync(
                dbContext, userManager, roleManager);

            Log.Information(
                "Database migration and seeding completed.");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex,
                "Error during database migration or seeding.");
            throw;
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    //  MIDDLEWARE PIPELINE
    //  ⚠️ Order is critical — do not rearrange.
    // ════════════════════════════════════════════════════════════════════════

    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    // 1. HTTPS redirect
    app.UseHttpsRedirection();

    // 2. Static files (CSS, JS, images, uploads)
    app.UseStaticFiles();

    // 3. Serilog HTTP request logging
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate =
            "HTTP {RequestMethod} {RequestPath} " +
            "responded {StatusCode} in {Elapsed:0.0000} ms";
    });

    // 4. Routing — must come before auth middleware
    app.UseRouting();

    // 5. Session — must come after UseRouting
    app.UseSession();

    // 6. Authentication — who are you?
    app.UseAuthentication();

    // 7. Authorization — what are you allowed to do?
    app.UseAuthorization();

    // ════════════════════════════════════════════════════════════════════════
    //  ROUTE CONFIGURATION
    // ════════════════════════════════════════════════════════════════════════

    // Areas route (for future Admin area expansion)
    app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
    );

    // Default route
    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}"
    );

    Log.Information("NewSCG application started successfully.");

    await app.RunAsync();
}
catch (HostAbortedException)
{
    // ── Expected during EF Core design-time commands ──────────────────────
    // Add-Migration / Update-Database intentionally abort the host
    // after scanning the DbContext. This is NOT a real crash.
    Log.Information(
        "Host aborted by EF Core tooling — this is expected.");
}
catch (Exception ex)
{
    // ── Real unexpected startup failure ───────────────────────────────────
    Log.Fatal(ex, "NewSCG application failed to start.");
}
finally
{
    // Flush and close all Serilog sinks before exit
    await Log.CloseAndFlushAsync();
}