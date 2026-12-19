using Amazon;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MyUAAcademiaB;
using MyUAAcademiaB.Authorization;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Demo;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Middlewares;
using MyUAAcademiaB.Repository;
using MyUAAcademiaB.Services;
using System.Diagnostics;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Récupération des secrets depuis AWS Secrets Manager en production
if (!builder.Environment.IsDevelopment() &&
    builder.Configuration["AWS_SECRETS_ENABLED"] == "true")
{
    var secretName = "myua-secrets";
    var region = "us-east-1";

    var client = new AmazonSecretsManagerClient(RegionEndpoint.GetBySystemName(region));

    var request = new GetSecretValueRequest { SecretId = secretName };
    var response = await client.GetSecretValueAsync(request);

    var secrets = JsonSerializer.Deserialize<Dictionary<string, string>>(response.SecretString)!;

    foreach (var secret in secrets)
    {
        Environment.SetEnvironmentVariable(secret.Key, secret.Value);
    }

    builder.Configuration.AddEnvironmentVariables();
}

// RÉCUPÉRATION ET VALIDATION DES CONFIGURATIONS
var authKey = builder.Configuration.GetRequiredSection("Key").Value!;
var configKey = builder.Environment.IsDevelopment() ? "LOCAL_FRONTEND_URL" : "FRONTEND_URL";

// Config Kestrel (port, HTTP vs HTTPS)
builder.WebHost.ConfigureKestrel(options =>
{
    var port = int.Parse(Environment.GetEnvironmentVariable("PORT") ?? "8080");

    if (builder.Environment.IsDevelopment())
    {
        var httpPass = builder.Configuration["HTTPS_PASS"]
            ?? throw new InvalidOperationException("HTTPS_PASS is missing in dev env.");
        var httpFile = builder.Configuration["HTTPS_FILE"]
            ?? throw new InvalidOperationException("HTTPS_FILE is missing in dev env.");

        options.ListenLocalhost(port, listenOptions =>
        {
            listenOptions.UseHttps(httpFile, httpPass);
        });
    }
    else if (builder.Environment.IsEnvironment("Testing"))
    {
        options.ListenLocalhost(port);
    }
    else
    {
        options.Listen(System.Net.IPAddress.Any, port);
    }
});

// Controllers + JSON
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Toute erreur de validation automatique devient { success, message, errors }
        options.InvalidModelStateResponseFactory = ctx =>
        {
            var errors = ctx.ModelState
                .Where(e => e.Value is { Errors.Count: > 0 })
                .ToDictionary(
                    e => e.Key,
                    e => e.Value!.Errors
                        .Select(x => string.IsNullOrWhiteSpace(x.ErrorMessage) ? "Valeur invalide." : x.ErrorMessage)
                        .ToArray());

            var message = errors.Values.SelectMany(x => x).FirstOrDefault() ?? "Requête invalide.";
            return new BadRequestObjectResult(new ApiError(message, Errors: errors));
        };
    })
    .AddJsonOptions(x =>
    {
        x.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        x.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    });

// Register custom exception handler for dependency injection
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// AutoMapper
builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfiles));

// Repositories
builder.Services.AddScoped<IBillInterface, BillRepository>();
builder.Services.AddScoped<IBulletinInterface, BulletinRepository>();
builder.Services.AddScoped<IEmployeeInterface, EmployeeRepository>();
builder.Services.AddScoped<IClasseInterface, ClasseRepository>();
builder.Services.AddScoped<IClasseCourseInterface, ClasseCourseRepository>();
builder.Services.AddScoped<ICourseInterface, CourseRepository>();
builder.Services.AddScoped<IProgramInterface, ProgramRepository>();
builder.Services.AddScoped<IUserInterface, UserRepository>();
builder.Services.AddScoped<IDemoStatsInterface, DemoStatsRepository>();
builder.Services.AddScoped<IUserCourseInterface, UserCourseRepository>();
builder.Services.AddScoped<IUserProgramInterface, UserProgramRepository>();
builder.Services.AddScoped<IContractInterface, ContractRepository>();

// Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IBillService, BillService>();
builder.Services.AddScoped<IBulletinService, BulletinService>();
builder.Services.AddScoped<IClasseCourseService, ClasseCourseService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<ISchoolReportService, SchoolReportService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IUserProgramService, UserProgramService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<JwtService>();
builder.Services.Configure<SessionsOptions>(builder.Configuration.GetSection(SessionsOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISessionCalendar, SessionCalendar>();
builder.Services.AddScoped<IUserCourseService, UserCourseService>();

// Helpers
builder.Services.AddScoped<IAuthorizationHandler, ActiveStudentHandler>();

// Auth JWT
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            RoleClaimType = ClaimTypes.Role,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Issuer"],
            ValidAudience = builder.Configuration["Issuer"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authKey))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.Request.Cookies.ContainsKey("SESSION_ID"))
                {
                    context.Token = context.Request.Cookies["SESSION_ID"];
                }
                return Task.CompletedTask;
            },
            // Jeton refusé (expiré, signature) : utile au débogage, sans bruit à chaque requête valide
            OnAuthenticationFailed = context =>
            {
                context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Auth").LogInformation("Jeton refusé : {Reason}", context.Exception.Message);
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("NotDemo", p => p.RequireAuthenticatedUser().AddRequirements(new NotDemoRequirement()));
    options.AddPolicy("ActiveStudent", policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new ActiveStudentRequirement()));
});
builder.Services.AddSingleton<IAuthorizationHandler, NotDemoHandler>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ForbiddenCodeResultHandler>();


// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "MYUAA API",
        Version = "v1"
    });
});

// CORS (un seul bloc, une seule politique)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var frontendUrl = builder.Configuration[configKey]
            ?? throw new InvalidOperationException($"{configKey} is missing.");
        policy.WithOrigins(frontendUrl)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Rate limiting (10 requêtes/minute par IP sur les routes d'auth)
// IP du visiteur pour la limitation : en-tête posé par Vercel (ClientIp__Header), sinon l'IP de connexion
var clientIpHeader = ProxyHeaders.TrustedClientIpHeader(builder.Configuration);
string ClientIp(HttpContext ctx) => ProxyHeaders.ClientIp(ctx, clientIpHeader);
static bool IsStaff(HttpContext ctx) =>
    ctx.User.IsInRole(nameof(UserRole.Admin)) ||
    ctx.User.IsInRole(nameof(UserRole.Director)) ||
    ctx.User.IsInRole(nameof(UserRole.Secretary));

builder.Services.AddRateLimiter(o =>
{
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await ctx.HttpContext.Response.WriteAsJsonAsync(new
        {
            success = false,
            code = "RATE_LIMITED",
            message = "Trop de tentatives. Réessayez dans quelques instants."
        }, ct);
    };

    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));

    o.AddPolicy("demo", ctx => RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));

    o.AddPolicy("signup", ctx => IsStaff(ctx)
        ? RateLimitPartition.GetNoLimiter("staff")
        : RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
});

// Base de données
builder.Services.AddDbContext<DataContext>(options =>
{
    var npgsqlConn = "";
    if (builder.Environment.IsDevelopment())
    {
        npgsqlConn = builder.Configuration.GetConnectionString("DefaultConnection");
    }
    else
    {
        // Railway config
        //var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL")
        //    ?? throw new InvalidOperationException("DATABASE_URL is missing for prod.");
        //var uri = new Uri(databaseUrl);
        //var userInfo = uri.UserInfo.Split(':');
        //npgsqlConn = $"Host={uri.Host};Port={uri.Port};Database={uri.AbsolutePath.TrimStart('/')};Username={userInfo[0]};Password={userInfo[1]}";

        // Render & AWS config
        var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? throw new InvalidOperationException("DATABASE_URL is missing for prod.");

        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':');
        var port = uri.Port == -1 ? 5432 : uri.Port;

        // Récupère sslmode depuis les query params
        var queryParams = System.Web.HttpUtility.ParseQueryString(uri.Query);
        var sslMode = queryParams["sslmode"] ?? "require";

        npgsqlConn = $"Host={uri.Host};Port={port};Database={uri.AbsolutePath.TrimStart('/')};Username={userInfo[0]};Password={Uri.UnescapeDataString(userInfo[1])};SSL Mode={sslMode};Trust Server Certificate=true";
    }

    options.UseNpgsql(npgsqlConn, x =>
    {
        x.MigrationsAssembly("MyUAAcademiaB");
        x.MigrationsHistoryTable("__EFMigrationsHistory", "public");
    }).UseSnakeCaseNamingConvention();
});

builder.Services.AddScoped<Seed>();
builder.Services.AddScoped<DemoData>();

// Démo remise à zéro chaque nuit ; pas en Testing, où chaque test prépare sa base
if (builder.Configuration.GetValue<bool>("Demo:Enabled") && !builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddHostedService<DemoResetService>();

// Logging
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// ══════════════════════════════════════════
// HSTS d'un an : la version Vercel appelle l'API Render sans CloudFront, c'est donc à l'API de l'envoyer
builder.Services.AddHsts(o => o.MaxAge = TimeSpan.FromDays(365));

var app = builder.Build(); // séparation config / pipeline
// ══════════════════════════════════════════

// En-têtes du proxy (IP du visiteur, HTTPS) : ForwardedHeaders__ForwardLimit = nombre de proxys devant l'API
app.UseForwardedHeaders(ProxyHeaders.Options(app.Configuration));

// nosniff sur toutes les réponses, erreurs comprises : OnStarting survit au nettoyage fait par le gestionnaire d'exceptions.
// no-store : les réponses portent des données personnelles, aucun relais (Vercel, CloudFront) ni navigateur ne doit les garder.
// Une réponse qui fixe déjà sa propre politique de cache la garde.
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers.XContentTypeOptions = "nosniff";
        if (string.IsNullOrEmpty(context.Response.Headers.CacheControl)) context.Response.Headers.CacheControl = "no-store";
        return Task.CompletedTask;
    });
    await next();
});

// En-tête secret de CloudFront (AWS) : avant tout le reste, Swagger et fichiers compris ; inactif sans OriginVerify__Secret
app.UseMiddleware<OriginVerifyMiddleware>();

// Error handling
app.UseExceptionHandler();

// HSTS hors développement (envoyé seulement sur HTTPS, d'où l'importance de X-Forwarded-Proto ci-dessus)
if (!app.Environment.IsDevelopment()) app.UseHsts();

// Swagger UI
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "MYUAA API v1");
    if (!app.Environment.IsDevelopment())
        c.SupportedSubmitMethods();
});

// Uploads (statique, avant les controllers)
var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");
if (!Directory.Exists(uploadsPath))
{
    Directory.CreateDirectory(uploadsPath);
}

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/Uploads/StudentsAdmission", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/Uploads"
});

// Middleware to log request duration (in ms) for each request
app.Use(async (context, next) =>
{
    var chronometre = System.Diagnostics.Stopwatch.StartNew();

    await next(context);

    chronometre.Stop();
    app.Logger.LogDebug("{Method} {Path} : {Elapsed} ms", context.Request.Method, context.Request.Path, chronometre.ElapsedMilliseconds);
});

// CORS (avant auth — pour gérer le preflight OPTIONS)
app.UseCors();

// Auth (dans le bon ordre : d'abord identifier, ensuite autoriser)
app.UseAuthentication();
if (!app.Environment.IsEnvironment("Testing")) app.UseRateLimiter();
app.UseAuthorization();

// Controllers
app.MapControllers();

// HTTPS redirection (en dev uniquement, car en prod c'est géré par le reverse proxy)
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Migrations, seed et démo au démarrage : voir StartupDatabase (Testing, CI full-stack, pipeline de Render)
var startup = StartupDatabase.For(app.Environment.IsEnvironment("Testing"),
    app.Configuration.GetValue<bool?>("Database:MigrateOnStartup"));
if (startup.Prepare)
{
    using (var scope = app.Services.CreateScope())
    {
        // Durée de chaque étape dans les logs : si un déploiement expire, on sait laquelle a traîné
        var watch = Stopwatch.StartNew();
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();
        if (startup.Migrate)
        {
            db.Database.Migrate();
            app.Logger.LogInformation("Migrations : {Elapsed} ms", watch.ElapsedMilliseconds);
        }
        else if (StartupDatabase.PendingMigrationsProblem(db) is { } pending)
            throw new InvalidOperationException(pending);
        else
            app.Logger.LogInformation("Migrations déjà appliquées par le pipeline ({Elapsed} ms)", watch.ElapsedMilliseconds);

        // Une valeur d'enum que plus aucun membre ne lit (incident AWS du 2026-12-13) : signalée dès le démarrage,
        // pas au premier 500. L'API démarre quand même : la démo et les autres tables restent utilisables.
        if (EnumValueAudit.Describe(await EnumValueAudit.FindAsync(db)) is { } unreadableEnums)
            app.Logger.LogError("{Problem}", unreadableEnums);

        watch.Restart();
        scope.ServiceProvider.GetRequiredService<Seed>().SeedDataContext();
        app.Logger.LogInformation("Seed : {Elapsed} ms", watch.ElapsedMilliseconds);

        // Compte admin réel pour la CI full-stack : Testing seulement, sur demande explicite
        var e2eAccounts = E2EAccounts.Apply(db, scope.ServiceProvider.GetRequiredService<IAuthService>(), app.Configuration, app.Environment);
        if (e2eAccounts != null) app.Logger.LogWarning("{Result}", e2eAccounts);

        // Mot de passe du compte admin par la configuration (le compte institutionnel n'a pas d'autre moyen)
        var adminPassword = AdminPasswordBootstrap.Apply(db, scope.ServiceProvider.GetRequiredService<IAuthService>(), app.Configuration);
        if (adminPassword is { } result)
            app.Logger.LogWarning("{Result}", result.Message);
    }

    // Démo remise à zéro à chaque démarrage (un réveil sur Render, un déploiement). Un échec n'empêche pas l'API de démarrer.
    if (app.Configuration.GetValue<bool>("Demo:Enabled"))
    {
        var watch = Stopwatch.StartNew();
        try
        {
            using var scope = app.Services.CreateScope();
            var report = scope.ServiceProvider.GetRequiredService<DemoData>().Reset();
            app.Logger.LogInformation("{Report} ({Elapsed} ms)", report?.ToString() ?? "Démo absente.", watch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, "Remise à zéro de la démo impossible.");
        }
    }
}

// Pour le front : réveille l'API et la base (offres gratuites endormies) et dit quand tout répond
app.MapGet("/api/health", async (DataContext db) => await db.Database.CanConnectAsync()
        ? Results.Ok(new ApiDone("L'API et la base répondent."))
        : Results.Json(new ApiError("La base de données ne répond pas."), statusCode: StatusCodes.Status503ServiceUnavailable))
    .AllowAnonymous();

// Redirection vers Swagger
app.MapGet("/", () => Results.Redirect("/swagger"));
app.Run();

// Partial class pour les tests d'intégration (WebApplicationFactory)
public partial class Program { }