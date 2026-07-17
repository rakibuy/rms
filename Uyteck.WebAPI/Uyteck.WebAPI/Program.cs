using Uyteck.Application.Mappings;
using Uyteck.Application.Services.Implementations;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Application.Validators;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Uyteck.Infrastructure.Repositories;
using Uyteck.WebAPI.Hubs;
using Uyteck.WebAPI.Middleware;
using Uyteck.WebAPI.Services;
using FluentValidation;
using Npgsql;
using Hangfire;
using Hangfire.MemoryStorage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using NSwag;
using NSwag.Generation.Processors.Security;
using Serilog;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// Export Configuration (ClosedXML + QuestPDF)
// ============================================
// ClosedXML: FREE Excel generation (No license required!)
// QuestPDF: Community edition for PDF generation
// No license configuration needed!



// ? Enable legacy timestamp behavior 
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// ============================================
// Configure Serilog
// ============================================
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// ============================================
// Configure Services
// ============================================



// ─── NpgsqlDataSource ────────────────────────────────────────────────────
// Embeddings are stored as JSON float arrays (embedding_json text column),
// so pgvector type registration is not required here.
var npgsqlDataSourceBuilder = new NpgsqlDataSourceBuilder(
    builder.Configuration.GetConnectionString("DefaultConnection"));
npgsqlDataSourceBuilder.EnableDynamicJson();
var npgsqlDataSource = npgsqlDataSourceBuilder.Build();

// Configure ApplicationDbContext.
builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
{
    options.UseNpgsql(npgsqlDataSource);

    // Enable sensitive data logging in development
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
});

// Memory Cache
builder.Services.AddMemoryCache();

// Session Management
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins("https://dailyenglishpractice.tech", "http://dailyenglishpractice.tech", "https://api.dailyenglishpractice.tech",
                "http://api.dailyenglishpractice.tech", "https://rms.uytechltd.com", "http://rms.uytechltd.com",
                "https://rms-admin.uytechltd.com", "http://rms-admin.uytechltd.com",
                "https://rms-api.uytechltd.com", "http://rms-api.uytechltd.com",
                "https://rms-web.uytechltd.com", "http://rms-web.uytechltd.com",
                "http://localhost:4200", "https://localhost:4200", "http://localhost:3000")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials(); // Required for SignalR
    });
});

// SignalR
builder.Services.AddSignalR();

// Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("contact", limiterOptions =>
    {
        limiterOptions.PermitLimit = 5;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("auth", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });

    // WhatsApp: max 10 send requests per minute
    options.AddFixedWindowLimiter("whatsapp", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });

    // SMS: max 20 sends per minute
    options.AddFixedWindowLimiter("sms", limiterOptions =>
    {
        limiterOptions.PermitLimit = 20;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });

    // Public order placement (QR "Scan & Order"): more generous than the contact form since real
    // customers place/poll real orders through it, but still bounded per IP.
    options.AddFixedWindowLimiter("public-order", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });

    options.RejectionStatusCode = 429;
});

// AutoMapper
builder.Services.AddAutoMapper(typeof(AutoMapperProfile));

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

// HttpClient for Grok AI
builder.Services.AddHttpClient("GrokClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
    client.DefaultRequestHeaders.Add("User-Agent", "Uyteck-GrokAI");
});

// HttpClient for LanguageTool (Grammar Check)
builder.Services.AddHttpClient("LanguageToolClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "Uyteck-GrammarCheck");
});

// HttpClient for SMS (SSL Wireless)
builder.Services.AddHttpClient("SmsClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
    client.DefaultRequestHeaders.Add("User-Agent", "Uyteck-SMS");
});

// HttpClient for Green API (WhatsApp)
builder.Services.AddHttpClient("WhatsAppClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "Uyteck-WhatsApp");
});

// HttpClient for Google AI Studio writing scoring
builder.Services.AddHttpClient("GoogleAiStudioWritingClient", client =>
{
    var timeoutSeconds = int.TryParse(builder.Configuration["GoogleAiStudioForWrinth:Timeout"], out var timeout)
        ? timeout
        : 60;

    client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
    client.DefaultRequestHeaders.Add("User-Agent", "Uyteck-GoogleAiStudioWriting");
});

// ─── HttpClients for Payment Gateways (Phase 13) ─────────────────────────────
builder.Services.AddHttpClient("BkashClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "Uyteck-Bkash");
});
builder.Services.AddHttpClient("SslCommerzClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "Uyteck-SslCommerz");
});
builder.Services.AddHttpClient("StripeClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "Uyteck-Stripe");
});
builder.Services.AddHttpClient("PayPalClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "Uyteck-PayPal");
});


// Hangfire background jobs
builder.Services.AddHangfire(config =>
{
    config
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UseMemoryStorage();
});
builder.Services.AddHangfireServer();

// Repository Pattern & Unit of Work
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IDbContextAccessor, DbContextAccessor>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IMenuRepository, MenuRepository>();
builder.Services.AddScoped<IRoleMenuPermissionRepository, RoleMenuPermissionRepository>();
builder.Services.AddScoped<IBranchRepository, BranchRepository>();
builder.Services.AddScoped<IMenuItemCategoryRepository, MenuItemCategoryRepository>();
builder.Services.AddScoped<IMenuItemRepository, MenuItemRepository>();
builder.Services.AddScoped<IAddonRepository, AddonRepository>();
builder.Services.AddScoped<ITableRepository, TableRepository>();
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IMembershipLevelRepository, MembershipLevelRepository>();
builder.Services.AddScoped<ICouponRepository, CouponRepository>();
builder.Services.AddScoped<IRawMaterialRepository, RawMaterialRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
builder.Services.AddScoped<IRecipeRepository, RecipeRepository>();
builder.Services.AddScoped<IDeliveryPersonRepository, DeliveryPersonRepository>();
builder.Services.AddScoped<IDeliveryRepository, DeliveryRepository>();
builder.Services.AddScoped<IEmployeeProfileRepository, EmployeeProfileRepository>();
builder.Services.AddScoped<IExpenseRepository, ExpenseRepository>();
builder.Services.AddScoped<IStockTransferRepository, StockTransferRepository>();


// Application Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IMenuCategoryService, MenuCategoryService>();
builder.Services.AddScoped<IRoleMenuPermissionService, RoleMenuPermissionService>();
builder.Services.AddScoped<IExportService, ExportService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IAppSettingService, AppSettingService>();
builder.Services.AddScoped<IWhatsAppService, WhatsAppService>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddScoped<IEmailTemplateService, EmailTemplateService>();
builder.Services.AddScoped<ISmsService, SslWirelessSmsService>();
builder.Services.AddScoped<IBranchService, BranchService>();
builder.Services.AddScoped<IMenuItemCategoryService, MenuItemCategoryService>();
builder.Services.AddScoped<IMenuItemService, MenuItemService>();
builder.Services.AddScoped<IAddonService, AddonService>();
builder.Services.AddScoped<ITableService, TableService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IMembershipLevelService, MembershipLevelService>();
builder.Services.AddScoped<ICouponService, CouponService>();
builder.Services.AddScoped<IBirthdayRewardJob, BirthdayRewardJob>();
builder.Services.AddScoped<IRawMaterialService, RawMaterialService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
builder.Services.AddScoped<IPurchaseReturnService, PurchaseReturnService>();
builder.Services.AddScoped<IRecipeService, RecipeService>();
builder.Services.AddScoped<IDeliveryPersonService, DeliveryPersonService>();
builder.Services.AddScoped<IDeliveryService, DeliveryService>();
builder.Services.AddScoped<IEmployeeProfileService, EmployeeProfileService>();
builder.Services.AddScoped<IShiftService, ShiftService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<ILeaveRequestService, LeaveRequestService>();
builder.Services.AddScoped<IPayrollService, PayrollService>();
builder.Services.AddScoped<IExpenseCategoryService, ExpenseCategoryService>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IRecurringExpenseJob, RecurringExpenseJob>();
builder.Services.AddScoped<ITaxRuleService, TaxRuleService>();
builder.Services.AddScoped<IAccountingReportService, AccountingReportService>();
builder.Services.AddScoped<IJournalEntryService, JournalEntryService>();
builder.Services.AddScoped<IReportService, ReportService>();

// ─── Multi-Branch Rollout & Printer Management (Phase 12) ────────────────────────
builder.Services.AddScoped<IStockTransferService, StockTransferService>();
builder.Services.AddScoped<IPrinterService, PrinterService>();
builder.Services.AddScoped<IPrintJobService, PrintJobService>();

// ─── Payments, Security & Integrations (Phase 13) ────────────────────────────────
builder.Services.AddScoped<IIpRestrictionRuleService, IpRestrictionRuleService>();
builder.Services.AddScoped<IPaymentGatewayService, PaymentGatewayService>();
builder.Services.AddScoped<IBackupService, BackupService>();

// ─── Public Digital Menu / QR Ordering (Phase 11) — unauthenticated "Scan & Order" flow ──────────
builder.Services.AddScoped<IPublicMenuService, PublicMenuService>();
builder.Services.AddScoped<IPublicOrderService, PublicOrderService>();
builder.Services.AddSingleton<IQrCodeService, QrCodeService>(); // stateless renderer, no DB dependency

builder.Services.AddSingleton<ICacheService, CacheService>();
builder.Services.AddSingleton<IMonitoringService, MonitoringService>();

// Permission cache invalidation — clears the 15-min per-user permission cache
// (used by RequireMenuUrlPermission/RequireMenuPermission) whenever a user's roles
// or a role's menu-permissions change, so updates apply immediately.
builder.Services.AddSingleton<IPermissionCacheInvalidator, PermissionCacheInvalidator>();

// ─── Notification System ──────────────────────────────────────────────────────
// INotificationPusher: Singleton — IHubContext<T> is Singleton-safe
builder.Services.AddSingleton<INotificationPusher, SignalRNotificationPusher>();
// INotificationService: Scoped — uses IDbContextAccessor (Scoped)
builder.Services.AddScoped<INotificationService, NotificationService>();

// ─── AI Knowledge Assistant Services ─────────────────────────────────────────
// EmbeddingService is Singleton: LocalEmbedder loads the ONNX model once and reuses it
// across all requests. IMemoryCache (also Singleton) is safe to inject here.
builder.Services.AddSingleton<IEmbeddingService, EmbeddingService>();
builder.Services.AddScoped<IVectorSearchService, VectorSearchService>();
builder.Services.AddScoped<IChatSessionService, ChatSessionService>();
builder.Services.AddScoped<IVectorSyncService, VectorSyncService>();
builder.Services.AddScoped<IKnowledgeAssistantService, KnowledgeAssistantService>();
// GeminiAiService is an internal service (not registered via interface)
builder.Services.AddScoped<GeminiAiService>();

// ============================================
// Health Checks
// ============================================
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>(
        name: "database",
        failureStatus: HealthStatus.Unhealthy,
        tags: new[] { "db", "sql", "postgres" })
    .AddCheck("self", () => HealthCheckResult.Healthy("API is running"), tags: new[] { "live" });



// ============================================
// JWT Authentication
// Step 9: Validate JWT secret — must be configured in production
// ============================================
var jwtSecret = builder.Configuration["Jwt:Secret"];
if (string.IsNullOrEmpty(jwtSecret))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException(
            "Jwt:Secret is not configured. Set it via environment variable Jwt__Secret in production.");

    jwtSecret = "DevOnly-LocalSecret-NotForProduction-ChangeThisInProd!";
    Log.Warning("⚠ Using default dev JWT secret. DO NOT USE IN PRODUCTION. Set Jwt:Secret in environment.");
}

var jwtIssuer   = builder.Configuration["Jwt:Issuer"]   ?? "Uyteck";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "UyteckUsers";
var key         = Encoding.ASCII.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),

        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,

        ValidateAudience = true,
        ValidAudience = jwtAudience,

        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    // Step 8: SignalR token — only accept access_token query param for hub paths
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path        = context.HttpContext.Request.Path;

            // Restrict query-string tokens to SignalR hubs only (prevents token leaking in logs for regular API calls)
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/notification-hub"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// Controllers with JSON configuration
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Enable case-insensitive property binding
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });

// ============================================
// NSwag OpenAPI Configuration
// ============================================
builder.Services.AddOpenApiDocument(config =>
{
    config.DocumentName = "v1";
    config.Title = "Enterprise API";
    config.Version = "1.0.0";
    config.Description = @"Enterprise ASP.NET Core 10 API with Clean Architecture

**Features:**
- Hierarchical RBAC (Role-Based Access Control)
- JWT Authentication
- PostgreSQL (Npgsql)
- Real-time Monitoring via SignalR
- Health Checks

**Getting Started:**
1. Login with credentials: admin / Admin@123
2. Use the JWT token in Authorization header
3. Try the demo endpoints to see features in action";

    // Add JWT Bearer security
    config.AddSecurity("Bearer", new OpenApiSecurityScheme
    {
        Type = OpenApiSecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter 'Bearer' [space] and then your valid JWT token."
    });

    config.OperationProcessors.Add(new AspNetCoreOperationSecurityScopeProcessor());
});

var app = builder.Build();

// ============================================
// Configure Middleware Pipeline
// ============================================

// Global Error Handling
app.UseMiddleware<GlobalExceptionMiddleware>();

// Performance Monitoring
app.UseMiddleware<PerformanceMonitoringMiddleware>();

if (app.Environment.IsDevelopment())
{
    // NSwag OpenAPI JSON endpoint (serves at /swagger/v1/swagger.json)
    app.UseOpenApi();

    // NSwag Swagger UI (default at /swagger)
    app.UseSwaggerUi();

    // Optional: Uncomment to enable ReDoc UI (at /redoc)
    // app.UseReDoc(config =>
    // {
    //     config.Path = "/redoc";
    //     config.DocumentPath = "/swagger/v1/swagger.json";
    // });

    // Optional: Uncomment to enable Scalar UI (at /scalar)
    // NOTE: Requires: dotnet add package Scalar.AspNetCore
    // using Scalar.AspNetCore;
    // app.MapScalarApiReference();
}

//if (app.Environment.IsDevelopment())
//{
//    app.UseOpenApi(options =>
//    {
//        options.Path = "/swagger/v1/swagger.json";
//    });

//    app.UseSwaggerUi(options =>
//    {
//        options.Path = "/swagger";
//        options.DocumentPath = "/swagger/v1/swagger.json";
//    });
//}

// CORS MUST come before HTTPS redirection to handle preflight requests
app.UseCors("AllowAll");

// Serve uploaded files at /uploads/...
var uploadRoot = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(Path.Combine(uploadRoot, "uploads"));
app.UseStaticFiles();

app.UseHttpsRedirection();

// IP allow/block-list — evaluated early, before rate limiting/session/auth, so a blocked caller is
// rejected as cheaply as possible. Off by default (see IpRestrictionMiddleware doc comment) and has a
// hard-coded localhost/loopback safety exception, so it can never lock out this server itself.
app.UseMiddleware<IpRestrictionMiddleware>();

app.UseRateLimiter();;



app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

// Inject IServiceProvider into DbContext for fire-and-forget vector sync
app.UseMiddleware<VectorSyncContextMiddleware>();

// Step 5: Protect Hangfire dashboard — requires authenticated user
app.MapHangfireDashboard("/hangfire").RequireAuthorization();

app.MapControllers();

// ── SignalR Hubs ──────────────────────────────────────────────────────────────
app.MapHub<NotificationHub>("/notification-hub");

// ============================================
// Health Check Endpoints
// ============================================

// /health  — full detail (DB + self), returns JSON
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = JsonSerializer.Serialize(new
        {
            status  = report.Status.ToString(),
            uptime  = (DateTime.UtcNow - System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime()).ToString(@"d\.hh\:mm\:ss"),
            checks  = report.Entries.Select(e => new
            {
                name        = e.Key,
                status      = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration    = e.Value.Duration.TotalMilliseconds + "ms"
            }),
            timestamp = DateTime.UtcNow
        });
        await context.Response.WriteAsync(result);
    }
}).WithTags("Health").AllowAnonymous();

// /health/live  — liveness probe (is the process up? no DB check)
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
}).WithTags("Health").AllowAnonymous();

// /health/ready — readiness probe (DB must be reachable)
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("db")
}).WithTags("Health").AllowAnonymous();



// API Info Endpoint
app.MapGet("/api-info", () =>
{
    return Results.Ok(new
    {
        ApiName = "Enterprise API",
        Version = "1.0.0",
        Framework = ".NET 10",
        Features = new[]
        {
            "Clean Architecture",
            "JWT Authentication",
            "Hierarchical RBAC",
            "Menu-Based Authorization",
            "Real-time Monitoring",
            "Health Checks",
            "Real-Time Chat with SignalR"
        },
        ChatFeatures = new
        {
            RealTimeMessaging = true,
            FileTransfer = true,
            BroadcastMessages = true,
            RoleBasedMessaging = true,
            OnlineStatus = true
        },
        Documentation = "/swagger",
        ChatHub = "/chat-hub",
        Timestamp = DateTime.UtcNow
    });
}).WithTags("Health").WithName("ApiInfo");

// ============================================
// Startup Messages
// ============================================

Log.Information("==============================================");
Log.Information("Enterprise API — .NET 10 Clean Architecture");
Log.Information("==============================================");
Log.Information("Environment: {Environment}", app.Environment.EnvironmentName);
Log.Information("Swagger UI:  https://localhost:5001/swagger");
Log.Information("Health:      https://localhost:5001/health");
Log.Information("API Info:    https://localhost:5001/api-info");
Log.Information("Default Credentials: admin / Admin@123");
Log.Information("==============================================");

// ============================================
// Auto-apply EF Core Migrations + Seed Data
// ============================================
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<Uyteck.Infrastructure.Data.ApplicationDbContext>();

        // Inject service provider into DbContext for auto vector sync
        db.SetServiceProvider(app.Services);

        await db.Database.MigrateAsync();
        Log.Information("Database migration applied successfully.");

        // Seed default menus, SuperAdmin role, all permissions, and the SuperAdmin user
        var seederLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeeder");
        await Uyteck.Infrastructure.Data.DatabaseSeeder.SeedAsync(db, seederLogger);
    }
    catch (Exception ex)
    {
        Log.Fatal(ex, "Database migration failed on startup.");
        throw;
    }
}

// ── Hangfire recurring jobs ─────────────────────────────────────────────────────
// Birthday reward: daily, grants Loyalty:BirthdayBonusPoints to customers whose birthday is today.
RecurringJob.AddOrUpdate<IBirthdayRewardJob>(
    "birthday-reward-job",
    job => job.RunAsync(),
    Cron.Daily);

// Recurring expenses: daily, clones a new PENDING Expense for every recurring template whose
// NextRecurrenceDate has arrived, then advances that template's own NextRecurrenceDate.
RecurringJob.AddOrUpdate<IRecurringExpenseJob>(
    "recurring-expense-job",
    job => job.RunAsync(),
    Cron.Daily);

// ── Pre-warm embedding model ──────────────────────────────────────────────────
// LocalEmbedder downloads (~21 MB) and loads the ONNX model on first use.
// Doing it at startup avoids a slow first request in production.
try
{
    var embeddingService = app.Services.GetRequiredService<IEmbeddingService>();
    _ = embeddingService.GenerateEmbeddingAsync("warmup", CancellationToken.None);
    Log.Information("Embedding model pre-warmed successfully.");
}
catch (Exception ex)
{
    Log.Warning(ex, "Embedding model pre-warm failed (non-fatal).");
}

try
{
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

