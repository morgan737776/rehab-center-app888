using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Versioning;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.RateLimiting;
using System.Data;
using System.Diagnostics;
using Polly;
using Polly.Extensions.Http;
using MediatR;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.API.Middleware;
using RehabCenter.API.Hubs;
using RehabCenter.API.Binders;
using RehabCenter.API.Extensions;
using RehabCenter.API.Services; // Для AuditLogBackgroundService
using Microsoft.FeatureManagement;
using Prometheus;
using Hangfire;
using Hangfire.AspNetCore;
using Hangfire.Dashboard;
using Hangfire.Redis.StackExchange;
using Hangfire.PostgreSql;
using DotNetCore.CAP;
using DotNetCore.CAP.PostgreSql;
using DotNetCore.CAP.RabbitMQ;
using DotNetCore.CAP.Dashboard;
using Microsoft.Extensions.DependencyInjection;
using Marten;
using Marten.Events.Projections;

var builder = WebApplication.CreateBuilder(args);

// V3.0: Application Insights для мониторинга
var appInsightsConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
if (!string.IsNullOrEmpty(appInsightsConnectionString))
{
    builder.Services.AddApplicationInsightsTelemetry(options =>
    {
        options.ConnectionString = appInsightsConnectionString;
        options.EnableAdaptiveSampling = builder.Configuration.GetValue<bool>("ApplicationInsights:EnableAdaptiveSampling", true);
        options.EnablePerformanceCounterCollectionModule = builder.Configuration.GetValue<bool>("ApplicationInsights:EnablePerformanceCounterCollectionModule", true);
        options.EnableDependencyTrackingTelemetryModule = builder.Configuration.GetValue<bool>("ApplicationInsights:EnableDependencyTrackingTelemetryModule", true);
    });
}

// Настройка Kestrel для увеличения лимита размера запроса (50MB для загрузки файлов) и HTTPS
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 50 * 1024 * 1024; // 50MB
    
    // HTTPS поддержка для Production
    var httpsEnabled = builder.Configuration.GetValue<bool>("HTTPS:Enabled", false);
    var httpsPort = builder.Configuration.GetValue<int>("HTTPS:Port", 443);
    var certPath = builder.Configuration["HTTPS:CertPath"];
    var keyPath = builder.Configuration["HTTPS:KeyPath"];
    
    if (httpsEnabled && !string.IsNullOrEmpty(certPath) && !string.IsNullOrEmpty(keyPath) && File.Exists(certPath) && File.Exists(keyPath))
    {
        options.ListenAnyIP(httpsPort, listenOptions =>
        {
            listenOptions.UseHttps(certPath, keyPath);
        });
        
        var logger = builder.Services.BuildServiceProvider().GetService<ILogger<Program>>();
        logger?.LogInformation("HTTPS enabled on port {Port} with certificate: {CertPath}", httpsPort, certPath);
    }
    
    // HTTP поддержка (для Development или если HTTPS не настроен)
    var httpPort = builder.Configuration.GetValue<int>("HTTP:Port", 80);
    options.ListenAnyIP(httpPort);
    
    // ОПТИМИЗАЦИЯ: Увеличены лимиты для тяжелых операций
    options.Limits.MaxConcurrentConnections = 1000;
    options.Limits.MaxConcurrentUpgradedConnections = 1000;
    options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
});

// ✅ Database with connection pooling and read replica support
// Оптимизировано для быстрого запуска - отложенная инициализация
var defaultConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var readReplicaConnectionString = builder.Configuration.GetConnectionString("ReadReplica");
var readReplicaEnabled = builder.Configuration.GetValue<bool>("Database:ReadReplicaEnabled", false);

// Write database (primary)
builder.Services.AddDbContext<RehabCenterDbContext>(options =>
{
    var connectionString = defaultConnectionString ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    
    // Настройка connection pooling (оптимизировано для высокой нагрузки)
    var poolingConfig = builder.Configuration.GetSection("Database:ConnectionPooling");
    var minPoolSize = poolingConfig.GetValue<int>("MinPoolSize", 10); // Увеличено с 5 до 10
    var maxPoolSize = poolingConfig.GetValue<int>("MaxPoolSize", 50); // Увеличено с 20 до 50
    var connectionLifetime = poolingConfig.GetValue<int>("ConnectionLifetime", 0);
    
        var connectionStringWithPooling = $"{connectionString};Pooling=true;MinPoolSize={minPoolSize};MaxPoolSize={maxPoolSize};Connection Lifetime={connectionLifetime};Encoding=UTF8;Search Path=patient,clinical,rehab,scheduling,staff,identity,system,dictionaries,quality,mobile,social,messaging,cap,public";
        
        options.UseNpgsql(connectionStringWithPooling, npgsqlOptions =>
        {
            npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorCodesToAdd: null);
            npgsqlOptions.CommandTimeout(30);
            // ✅ Оптимизации для быстрого запуска - отложенная загрузка метаданных
            npgsqlOptions.UseRelationalNulls();
            npgsqlOptions.MigrationsAssembly("RehabCenter.Infrastructure");
            // ✅ Явно указываем таблицу истории миграций в схеме public (Chicken and Egg Fix)
            npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "public");
        });
    // ✅ Модульный монолит: snake_case именование для PostgreSQL
    options.UseSnakeCaseNamingConvention();
    // ✅ ВРЕМЕННО ОТКЛЮЧЕНО для первого запуска в чистой базе
    // options.ReplaceService<Microsoft.EntityFrameworkCore.Migrations.IHistoryRepository, RehabCenter.Infrastructure.Data.CustomPostgreSqlHistoryRepository>();
    
    // ✅ Отключаем автоматическую проверку модели при старте (ускоряет запуск)
    options.EnableServiceProviderCaching();
    options.EnableSensitiveDataLogging(false);
}, ServiceLifetime.Scoped);

// ✅ ЭТАП 2: DbContextFactory для изолированного доступа к AuditLog (асинхронное сохранение)
// Регистрируем factory вручную как singleton с фиксированными опциями (без использования scoped сервисов)
var connectionStringForFactory = defaultConnectionString ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
var poolingConfigForFactory = builder.Configuration.GetSection("Database:ConnectionPooling");
var minPoolSizeForFactory = poolingConfigForFactory.GetValue<int>("MinPoolSize", 5);
var maxPoolSizeForFactory = poolingConfigForFactory.GetValue<int>("MaxPoolSize", 20);
var connectionLifetimeForFactory = poolingConfigForFactory.GetValue<int>("ConnectionLifetime", 0);

var connectionStringWithPoolingForFactory = $"{connectionStringForFactory};Pooling=true;MinPoolSize={minPoolSizeForFactory};MaxPoolSize={maxPoolSizeForFactory};Connection Lifetime={connectionLifetimeForFactory};Encoding=UTF8;Search Path=patient,clinical,rehab,scheduling,staff,identity,system,dictionaries,quality,mobile,social,messaging,cap,public";

var factoryOptionsBuilder = new DbContextOptionsBuilder<RehabCenterDbContext>();
factoryOptionsBuilder.UseNpgsql(connectionStringWithPoolingForFactory, npgsqlOptions =>
{
    npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(30), errorCodesToAdd: null);
    npgsqlOptions.CommandTimeout(30);
    npgsqlOptions.UseRelationalNulls();
    npgsqlOptions.MigrationsAssembly("RehabCenter.Infrastructure");
});

// ✅ Модульный монолит: Применяем те же конвенции и сервисы для фабрики
factoryOptionsBuilder.UseSnakeCaseNamingConvention();
// factoryOptionsBuilder.ReplaceService<Microsoft.EntityFrameworkCore.Migrations.IHistoryRepository, RehabCenter.Infrastructure.Data.CustomPostgreSqlHistoryRepository>();

factoryOptionsBuilder.EnableServiceProviderCaching();
factoryOptionsBuilder.EnableSensitiveDataLogging(false);

var factoryOptions = factoryOptionsBuilder.Options;
builder.Services.AddSingleton<IDbContextFactory<RehabCenterDbContext>>(sp => 
    new RehabCenter.Infrastructure.Data.SimpleDbContextFactory(factoryOptions));

// Read replica database (optional, for read-only queries)
if (readReplicaEnabled && !string.IsNullOrEmpty(readReplicaConnectionString))
{
    builder.Services.AddDbContext<RehabCenterDbContext>(options =>
    {
        var poolingConfig = builder.Configuration.GetSection("Database:ConnectionPooling");
        var minPoolSize = poolingConfig.GetValue<int>("MinPoolSize", 5);
        var maxPoolSize = poolingConfig.GetValue<int>("MaxPoolSize", 20);
        var connectionLifetime = poolingConfig.GetValue<int>("ConnectionLifetime", 0);
        
        var connectionStringWithPooling = $"{readReplicaConnectionString};Pooling=true;MinPoolSize={minPoolSize};MaxPoolSize={maxPoolSize};Connection Lifetime={connectionLifetime};Encoding=UTF8;Search Path=patient,clinical,rehab,scheduling,staff,identity,system,dictionaries,quality,mobile,social,messaging,cap,public";
        
        options.UseNpgsql(connectionStringWithPooling, npgsqlOptions =>
        {
            npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorCodesToAdd: null);
            npgsqlOptions.CommandTimeout(30);
        });
        // ✅ Модульный монолит: Применяем конвенции для реплики
        options.UseSnakeCaseNamingConvention();
        options.ReplaceService<Microsoft.EntityFrameworkCore.Migrations.IHistoryRepository, RehabCenter.Infrastructure.Data.CustomPostgreSqlHistoryRepository>();
    }, ServiceLifetime.Scoped, ServiceLifetime.Scoped);
    
    // Создаем сервис для работы с read replica
    builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IReadOnlyDbContext>(sp =>
    {
        var optionsBuilder = new DbContextOptionsBuilder<RehabCenterDbContext>();
        var poolingConfig = builder.Configuration.GetSection("Database:ConnectionPooling");
        var minPoolSize = poolingConfig.GetValue<int>("MinPoolSize", 5);
        var maxPoolSize = poolingConfig.GetValue<int>("MaxPoolSize", 20);
        var connectionLifetime = poolingConfig.GetValue<int>("ConnectionLifetime", 0);
        
        var connectionStringWithPooling = $"{readReplicaConnectionString};Pooling=true;MinPoolSize={minPoolSize};MaxPoolSize={maxPoolSize};Connection Lifetime={connectionLifetime};Encoding=UTF8";
        
        optionsBuilder.UseNpgsql(connectionStringWithPooling);
        var context = new RehabCenterDbContext(optionsBuilder.Options);
        return new RehabCenter.Application.Services.ReadOnlyDbContext(context);
    });
}

// ⚡ Event Sourcing: Marten configuration for Rehabilitation module
// Настройка Marten для Event Sourcing с использованием схемы event_store
builder.Services.AddMarten(options =>
{
    var connectionString = defaultConnectionString ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    
    options.Connection(connectionString);
    
    // Используем схему event_store для хранения событий
    options.Events.DatabaseSchemaName = "event_store";
    
    // Настройка проекций (read models) - синхронизация с существующей таблицей rehab.rehabilitation_courses
    // TODO: Временно отключено из-за проблем с API Marten 7.x - требует рефакторинга
    // options.Projections.Add<RehabCenter.Application.Projections.RehabilitationProjection>(ProjectionLifecycle.Inline);
})
    // Используем существующее подключение к PostgreSQL
    .UseLightweightSessions();

// Redis Cache
var redisConnectionString = builder.Configuration.GetConnectionString("Redis");
var cacheEnabled = builder.Configuration.GetValue<bool>("Cache:Enabled", true);
if (cacheEnabled && !string.IsNullOrEmpty(redisConnectionString))
{
    // Добавляем IConnectionMultiplexer для расширенных функций (теги, паттерны)
    builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(sp =>
        StackExchange.Redis.ConnectionMultiplexer.Connect(redisConnectionString));
    
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnectionString;
        options.InstanceName = "RehabCenter:";
    });
}
else
{
    // Fallback to in-memory cache if Redis is not available
    builder.Services.AddDistributedMemoryCache();
}

// Identity
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
})
.AddEntityFrameworkStores<RehabCenterDbContext>()
.AddDefaultTokenProviders();

// JWT Authentication
// Приоритет: переменные окружения > appsettings.json
var jwtSecret = builder.Configuration["JWT:Secret"] 
    ?? Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? throw new InvalidOperationException("JWT Secret not configured. Set JWT_SECRET environment variable or configure JWT:Secret in appsettings.json");

if (string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    throw new InvalidOperationException("JWT Secret must be at least 32 characters long. Set JWT_SECRET environment variable with a secure random string.");
}

var key = Encoding.ASCII.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // В production обязательно используем HTTPS
    var isDevelopment = builder.Environment.IsDevelopment();
    options.RequireHttpsMetadata = !isDevelopment;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["JWT:Issuer"] ?? Environment.GetEnvironmentVariable("JWT_ISSUER") ?? "RehabCenterAPI",
        ValidateAudience = true,
        ValidAudience = builder.Configuration["JWT:Audience"] ?? Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? "RehabCenterClient",
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    // SignalR support
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            
            return Task.CompletedTask;
        }
    };
});

// Authorization Policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("RegistrarOrAbove", policy => policy.RequireRole("Admin", "Registrar"));
    options.AddPolicy("DoctorOrAbove", policy => policy.RequireRole("Admin", "Doctor"));
    options.AddPolicy("StaffOnly", policy => policy.RequireRole("Admin", "Doctor", "Nurse", "Therapist", "Manager"));
    options.AddPolicy("AdminOrManager", policy => policy.RequireRole("Admin", "Manager"));
});

// AutoMapper
builder.Services.AddAutoMapper(typeof(RehabCenter.Application.Mapping.MappingProfile));

// Application Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IPatientDeduplicationService, PatientDeduplicationService>();
builder.Services.AddScoped<IPatientConsentService, PatientConsentService>();
builder.Services.AddScoped<RehabCenter.Application.Services.INotificationService, NotificationService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.ISecurityService, RehabCenter.Application.Services.SecurityService>();

// Clinical Services (ЕМИАС)
builder.Services.AddScoped<IEncounterService>(sp =>
    new EncounterService(
        sp.GetRequiredService<RehabCenterDbContext>(),
        sp.GetRequiredService<AutoMapper.IMapper>(),
        sp.GetRequiredService<ILogger<EncounterService>>(),
        sp.GetRequiredService<IAuditService>(),
        sp.GetService<DotNetCore.CAP.ICapPublisher>() // CAP Publisher для Outbox Pattern
    ));
// ⭐ Clinical Rules Service (контроль качества)
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IClinicalRulesService, RehabCenter.Application.Services.ClinicalRulesService>();

builder.Services.AddScoped<IClinicalDocumentService>(sp =>
    new ClinicalDocumentService(
        sp.GetRequiredService<RehabCenterDbContext>(),
        sp.GetRequiredService<AutoMapper.IMapper>(),
        sp.GetRequiredService<ILogger<ClinicalDocumentService>>(),
        sp.GetRequiredService<IAuditService>(),
        sp.GetRequiredService<IDigitalSignatureService>(),
        sp.GetService<DotNetCore.CAP.ICapPublisher>(), // CAP Publisher для Outbox Pattern
        sp.GetService<IEncounterService>(), // EncounterService для умного завершения
        sp.GetService<RehabCenter.Application.Services.Interfaces.IClinicalRulesService>() // ClinicalRulesService для контроля качества
    ));
builder.Services.AddScoped<IClinicalOrderService, ClinicalOrderService>();

// ⭐ РЕЖИМ ОБХОД (Ward Round Mode v4.1)
builder.Services.AddScoped<IClinicalObservationService, ClinicalObservationService>();

// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
builder.Services.AddScoped<IOrderSetService, OrderSetService>();
builder.Services.AddScoped<IRehabilitationService, RehabilitationService>();

// ⭐ SMART REHAB CORE v4.0: Сервисы планирования реабилитации
builder.Services.AddScoped<IRehabPlanningService, RehabPlanningService>();
builder.Services.AddScoped<IMdtService, MdtService>();
builder.Services.AddScoped<IIcfService, IcfService>();
builder.Services.AddScoped<ISocialRequestService, SocialRequestService>();
builder.Services.AddScoped<IDrugInteractionService>(sp =>
    new DrugInteractionService(
        sp.GetRequiredService<RehabCenterDbContext>(),
        sp.GetRequiredService<ILogger<DrugInteractionService>>(),
        sp.GetService<INotificationService>()));
builder.Services.AddScoped<IOrderExecutionService>(sp =>
    new OrderExecutionService(
        sp.GetRequiredService<RehabCenterDbContext>(),
        sp.GetRequiredService<AutoMapper.IMapper>(),
        sp.GetRequiredService<ILogger<OrderExecutionService>>(),
        sp.GetRequiredService<IAuditService>(),
        sp.GetService<DotNetCore.CAP.ICapPublisher>() // CAP Publisher для Outbox Pattern
    ));
builder.Services.AddScoped<IEncounterDiagnosisService, EncounterDiagnosisService>();

// Billing and Inventory Services (для Outbox Pattern)
builder.Services.AddScoped<IBillingService, BillingService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IReportExportService, ReportExportService>();
builder.Services.AddScoped<RehabCenter.API.Services.BedNotificationService>();

// Social Monitoring Services
builder.Services.AddScoped<ICallRecordService, CallRecordService>();
builder.Services.AddScoped<IBlacklistService, BlacklistService>();
builder.Services.AddScoped<IWaitingListService, WaitingListService>();
builder.Services.AddScoped<ICommitteeSchedulingService, CommitteeSchedulingService>();
builder.Services.AddScoped<IResourceAllocationService, ResourceAllocationService>();
builder.Services.AddScoped<RehabCenter.Application.Services.StaffAvailabilityService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IAppointmentValidationService, RehabCenter.Application.Services.AppointmentValidationService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IReferenceDataService, RehabCenter.Application.Services.ReferenceDataService>();
builder.Services.AddScoped<RehabCenter.API.Services.ISignalRService, RehabCenter.API.Services.SignalRService>();

// Messenger Services
builder.Services.AddScoped<IConversationService, ConversationService>();
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IBroadcastService, BroadcastService>();

// Contract Services
builder.Services.AddScoped<IContractService, ContractService>();

// CSV Import Service
builder.Services.AddScoped<CsvImportService>();
builder.Services.AddScoped<IBackupService>(sp => 
    new BackupService(
        sp.GetRequiredService<IConfiguration>(),
        sp.GetRequiredService<ILogger<BackupService>>(),
        sp
    ));

// File Storage Service (поддерживает local, Azure Blob, S3)
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IFileStorageService>(sp =>
    new RehabCenter.Application.Services.FileStorageService(
        sp.GetRequiredService<IConfiguration>(),
        sp.GetRequiredService<ILogger<RehabCenter.Application.Services.FileStorageService>>()));

// Feature Flags Service
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IFeatureFlagService, RehabCenter.Application.Services.FeatureFlagService>();

// Feature Management
builder.Services.AddFeatureManagement();

// Quality Control Services
builder.Services.AddScoped<IQualityAnalyticsService, QualityAnalyticsService>();
builder.Services.AddScoped<RehabCenter.API.Services.IRouteOptimizationService, RehabCenter.API.Services.RouteOptimizationService>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<RehabCenter.API.Services.IMapsService, RehabCenter.API.Services.MapsService>();
builder.Services.AddScoped<RehabCenter.API.Services.IEMKService, RehabCenter.API.Services.EMKService>();

// EGISZ Service с Circuit Breaker
var egiszRetryPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
    .WaitAndRetryAsync(
        retryCount: 3,
        sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

var egiszCircuitBreakerPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
    .CircuitBreakerAsync(
        handledEventsAllowedBeforeBreaking: 5,
        durationOfBreak: TimeSpan.FromSeconds(30));

builder.Services.AddHttpClient("EGISZ", client =>
{
    var baseUrl = builder.Configuration["EGISZ:BaseUrl"] ?? "https://api.egisz.example.com/v1";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("EGISZ:TimeoutSeconds", 30));
    client.DefaultRequestHeaders.Add("Accept", "application/json");
})
.AddPolicyHandler(egiszRetryPolicy)
.AddPolicyHandler(egiszCircuitBreakerPolicy);
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IEGISZService, RehabCenter.Application.Services.EGISZService>();
// IDrugInteractionService уже зарегистрирован выше (строка 271) с INotificationService
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IEncounterSyncService, RehabCenter.Application.Services.EncounterSyncService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IIntegrationLogService, RehabCenter.Application.Services.IntegrationLogService>();

// V3.0: Smart Data Seeder для тестовых сценариев
builder.Services.AddScoped<RehabCenter.Infrastructure.Data.SmartDataSeeder>();
builder.Services.AddScoped<RehabCenter.API.Data.ClinicalDataSeeder>();
// V4.0: Smart Templates Seeder для умных осмотров
builder.Services.AddScoped<RehabCenter.API.Data.SmartTemplatesSeeder>();
// V4.0: Smart Assessments Seeder для создания тестовых осмотров
builder.Services.AddScoped<RehabCenter.API.Data.SmartAssessmentsSeeder>();
// V4.0: Workplace Test Data Seeder для создания тестовых данных "Мой кабинет"
builder.Services.AddScoped<RehabCenter.API.Data.WorkplaceTestDataSeeder>();
// Services Seeder для создания услуг и связей
builder.Services.AddScoped<RehabCenter.API.Data.ServicesSeeder>();
// Event Sourcing: Seeder для загрузки устаревших данных
builder.Services.AddScoped<RehabCenter.API.Data.LegacyRehabDataSeeder>();
// Event Sourcing: Обработчики событий реабилитации для уведомлений
builder.Services.AddScoped<RehabCenter.Application.Services.RehabilitationEventHandlers>();
builder.Services.AddScoped<RehabCenter.Application.Services.IMonitoringService, RehabCenter.Application.Services.MonitoringService>();

// V4.0: Structured Clinical Data Services
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IObservationsService, RehabCenter.Application.Services.ObservationsService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IScalesService, RehabCenter.Application.Services.ScalesService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IDocumentTemplateService, RehabCenter.Application.Services.DocumentTemplateService>();

// V4.0: Report Generation Service (для Auto-Summary)
builder.Services.AddScoped<RehabCenter.Application.Services.IReportGenerationService, RehabCenter.Application.Services.ReportGenerationService>();

// Paid Services Reports Service
builder.Services.AddScoped<RehabCenter.Application.Services.IPaidServicesReportService, RehabCenter.Application.Services.PaidServicesReportService>();

// Обновляем EMKService для поддержки IntegrationLogService
builder.Services.AddScoped<RehabCenter.API.Services.IEMKService>(sp =>
{
    var context = sp.GetRequiredService<RehabCenter.Infrastructure.Data.RehabCenterDbContext>();
    var logger = sp.GetRequiredService<ILogger<RehabCenter.API.Services.EMKService>>();
    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
    var mapsService = sp.GetService<RehabCenter.API.Services.IMapsService>();
    var egiszService = sp.GetService<RehabCenter.Application.Services.Interfaces.IEGISZService>();
    var integrationLogService = sp.GetService<RehabCenter.Application.Services.Interfaces.IIntegrationLogService>();
    
    return new RehabCenter.API.Services.EMKService(
        context,
        logger,
        httpClientFactory,
        mapsService,
        egiszService,
        integrationLogService);
});
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IDocumentExportService, RehabCenter.Application.Services.DocumentExportService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IDigitalSignatureService, RehabCenter.Application.Services.DigitalSignatureService>();
// CDA R2 Generation Service (для интеграции с ЕГИСЗ и РЭМД)
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.ICdaGenerationService>(sp =>
    new RehabCenter.Application.Services.CdaGenerationService(
        sp.GetRequiredService<RehabCenter.Infrastructure.Data.RehabCenterDbContext>(),
        sp.GetRequiredService<ILogger<RehabCenter.Application.Services.CdaGenerationService>>(),
        sp.GetRequiredService<IConfiguration>(),
        sp.GetService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>()));

// OCSP Client (для проверки отзыва сертификатов)
builder.Services.AddScoped<RehabCenter.Application.Services.OcspClient>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var logger = sp.GetRequiredService<ILogger<RehabCenter.Application.Services.OcspClient>>();
    var ocspUrl = configuration["CryptoPro:OcspUrl"];
    var timeoutSeconds = configuration.GetValue<int>("CryptoPro:OcspTimeoutSeconds", 30);
    var skipSslValidation = configuration.GetValue<bool>("CryptoPro:OcspSkipSslValidation", false);
    
    // Создаем HTTP клиент с настройками для OCSP
    var httpClientHandler = new System.Net.Http.HttpClientHandler();
    if (skipSslValidation)
    {
        httpClientHandler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
    }
    var httpClient = new System.Net.Http.HttpClient(httpClientHandler)
    {
        Timeout = TimeSpan.FromSeconds(timeoutSeconds)
    };
    
    return new RehabCenter.Application.Services.OcspClient(logger, httpClient, ocspUrl, timeoutSeconds, skipSslValidation);
});

// CryptoPro Validation Service (для проверки цифровых подписей ГОСТ)
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.ICryptoProValidationService>(sp =>
    new RehabCenter.Application.Services.CryptoProValidationService(
        sp.GetRequiredService<ILogger<RehabCenter.Application.Services.CryptoProValidationService>>(),
        sp.GetRequiredService<ILoggerFactory>(),
        sp.GetRequiredService<IConfiguration>(),
        sp.GetService<RehabCenter.Application.Services.OcspClient>()));
// Break-glass Access Service (Экстренный доступ)
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IBreakGlassService>(sp =>
    new RehabCenter.Application.Services.BreakGlassService(
        sp.GetRequiredService<RehabCenter.Infrastructure.Data.RehabCenterDbContext>(),
        sp.GetRequiredService<ILogger<RehabCenter.Application.Services.BreakGlassService>>(),
        sp.GetRequiredService<RehabCenter.Application.Services.Interfaces.IAuditService>(),
        sp.GetRequiredService<UserManager<RehabCenter.Core.Entities.ApplicationUser>>(),
        sp.GetService<RehabCenter.Application.Services.Interfaces.IEmailService>(),
        sp.GetService<RehabCenter.Application.Services.Interfaces.ISmsService>(),
        sp.GetService<RehabCenter.Application.Services.Interfaces.IPushNotificationService>(),
        sp.GetService<RehabCenter.Application.Services.Interfaces.IPatientConsentService>(),
        sp.GetService<IConfiguration>()));

// Event Sourcing сервисы
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IEventStoreService, RehabCenter.Application.Services.EventStoreService>();

builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IEmailService, RehabCenter.Application.Services.EmailService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.ISmsService, RehabCenter.Application.Services.SmsService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IPushNotificationService, RehabCenter.Application.Services.PushNotificationService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IVoipService, RehabCenter.Application.Services.VoipService>();
// ✅ ЭТАП 2: Асинхронное сохранение AuditLog через очередь
// Регистрируем AuditRepository для изолированного доступа к AuditLog
builder.Services.AddScoped<RehabCenter.Infrastructure.Data.IAuditRepository, RehabCenter.Infrastructure.Data.AuditRepository>();

// Регистрируем BackgroundService для асинхронного сохранения логов
builder.Services.AddSingleton<RehabCenter.API.Services.AuditLogBackgroundService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<RehabCenter.API.Services.AuditLogBackgroundService>());

// Регистрируем IAuditLogQueue (реализация через AuditLogBackgroundService)
builder.Services.AddSingleton<RehabCenter.Application.Services.Interfaces.IAuditLogQueue>(sp =>
    sp.GetRequiredService<RehabCenter.API.Services.AuditLogBackgroundService>());

// Обновляем регистрацию AuditService с новыми зависимостями
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IAuditService>(sp =>
{
    var auditRepository = sp.GetRequiredService<RehabCenter.Infrastructure.Data.IAuditRepository>();
    var logger = sp.GetRequiredService<ILogger<RehabCenter.Application.Services.AuditService>>();
    var configuration = sp.GetService<IConfiguration>();
    var auditLogQueue = sp.GetService<RehabCenter.Application.Services.Interfaces.IAuditLogQueue>();
    
    return new RehabCenter.Application.Services.AuditService(
        auditRepository,
        logger,
        configuration,
        auditLogQueue);
});
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IExportService, RehabCenter.Application.Services.ExportService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.ICacheService, RehabCenter.Application.Services.CacheService>();
builder.Services.AddMemoryCache();

// Retry Service для повторных попыток выполнения операций
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IRetryService, RehabCenter.Application.Services.RetryService>();

// Schema Repair Service
builder.Services.AddScoped<RehabCenter.Infrastructure.Persistence.SchemaRepairService>();

// HangfireJobs Service
builder.Services.AddScoped<RehabCenter.Infrastructure.Jobs.HangfireJobs>();

// HTTP Response Compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
    options.MimeTypes = Microsoft.AspNetCore.ResponseCompression.ResponseCompressionDefaults.MimeTypes.Concat(new[]
    {
        "application/json",
        "application/javascript",
        "text/css",
        "text/html",
        "application/xml",
        "text/xml",
        "application/atom+xml",
        "text/plain",
        "application/vnd.api+json"
    });
});

builder.Services.Configure<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Fastest;
});

builder.Services.Configure<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Fastest;
});

// MediatR для Domain Events и CQRS
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(RehabCenter.Application.Services.PatientService).Assembly));

// Фоновые сервисы
builder.Services.AddScoped<RehabCenter.API.Services.AuditPartitionManagementService>();
builder.Services.AddHostedService<RehabCenter.API.Services.AuditCleanupBackgroundService>();

// ✅ ЭТАП 2: Materialized Views Refresh Service
builder.Services.AddHostedService<RehabCenter.API.Services.MaterializedViewRefreshService>();

// ✅ Сервисы для оптимизации запуска
// NOTE (modular-monolith refactor): disable background EF migrations. We bootstrap via EnsureCreated/manual SQL.
// builder.Services.AddHostedService<RehabCenter.API.Services.MigrationHostedService>(); // Миграции в фоне
builder.Services.AddSingleton<RehabCenter.API.Services.StartupTimer>(); // Мониторинг времени запуска

// OpenAI HttpClient с Circuit Breaker
builder.Services.AddHttpClient("OpenAI", client =>
{
    client.BaseAddress = new Uri("https://api.openai.com/v1/");
    client.Timeout = TimeSpan.FromSeconds(60);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
})
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
    .WaitAndRetryAsync(
        retryCount: 2,
        sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))))
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(
        handledEventsAllowedBeforeBreaking: 5,
        durationOfBreak: TimeSpan.FromSeconds(60)));

// SMS HttpClient
builder.Services.AddHttpClient("SMS");

// FCM HttpClient с Circuit Breaker
builder.Services.AddHttpClient("FCM", client =>
{
    client.BaseAddress = new Uri("https://fcm.googleapis.com/");
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
})
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(
        handledEventsAllowedBeforeBreaking: 5,
        durationOfBreak: TimeSpan.FromSeconds(30)));

// Anthropic HttpClient с Circuit Breaker
builder.Services.AddHttpClient("Anthropic", client =>
{
    client.BaseAddress = new Uri("https://api.anthropic.com/v1/");
    client.Timeout = TimeSpan.FromSeconds(60);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.DefaultRequestHeaders.Add("Content-Type", "application/json");
})
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
    .WaitAndRetryAsync(
        retryCount: 2,
        sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))))
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(
        handledEventsAllowedBeforeBreaking: 5,
        durationOfBreak: TimeSpan.FromSeconds(60)));

// Email HttpClient
builder.Services.AddHttpClient("Email");

// VoIP HttpClient
builder.Services.AddHttpClient("VoIP");

// Administration Services
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IUserActivityService, RehabCenter.Application.Services.UserActivityService>();
builder.Services.AddScoped<RehabCenter.Application.Services.Interfaces.IPermissionService>(sp =>
{
    var context = sp.GetRequiredService<RehabCenter.Infrastructure.Data.RehabCenterDbContext>();
    var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
    var logger = sp.GetRequiredService<ILogger<RehabCenter.Application.Services.PermissionService>>();
    return new RehabCenter.Application.Services.PermissionService(context, userManager, logger);
});

// Background Services
builder.Services.AddHostedService<RehabCenter.API.Services.BedNotificationBackgroundService>();
builder.Services.AddHostedService<RehabCenter.API.Services.MetricsService>();

// ⚡ Performance: Business Metrics Collector for Prometheus
// Collects business-critical metrics every 60 seconds for monitoring and alerting
builder.Services.AddHostedService<RehabCenter.API.Services.BusinessMetricsCollector>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? 
            new[] { "http://localhost:3000", "http://localhost:5173" };
        
        // В режиме Development добавляем поддержку локальных IP адресов
        if (builder.Environment.IsDevelopment())
        {
            // Используем SetIsOriginAllowed для гибкой проверки origins
            // Разрешаем localhost и любые локальные IP адреса (192.168.x.x, 10.x.x.x, 172.16-31.x.x)
            policy.SetIsOriginAllowed(origin =>
            {
                if (string.IsNullOrEmpty(origin))
                    return false;
                
                var uri = new Uri(origin);
                var host = uri.Host;
                var port = uri.Port;
                
                // Разрешаем localhost
                if (host == "localhost" || host == "127.0.0.1" || host == "::1")
                    return true;
                
                // Разрешаем локальные IP адреса (частные сети)
                if (host.StartsWith("192.168.") || 
                    host.StartsWith("10.") || 
                    host.StartsWith("172.16.") || host.StartsWith("172.17.") || 
                    host.StartsWith("172.18.") || host.StartsWith("172.19.") ||
                    host.StartsWith("172.20.") || host.StartsWith("172.21.") ||
                    host.StartsWith("172.22.") || host.StartsWith("172.23.") ||
                    host.StartsWith("172.24.") || host.StartsWith("172.25.") ||
                    host.StartsWith("172.26.") || host.StartsWith("172.27.") ||
                    host.StartsWith("172.28.") || host.StartsWith("172.29.") ||
                    host.StartsWith("172.30.") || host.StartsWith("172.31."))
                {
                    // Разрешаем стандартные порты frontend и API, а также любые другие порты для локальной сети
                    return true; // Разрешаем все порты для локальных IP адресов
                }
                
                // Проверяем явно указанные origins
                return allowedOrigins.Contains(origin);
            })
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
        }
        else
        {
            // В Production используем только явно указанные origins
            policy.WithOrigins(allowedOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
        }
    });
});

// SignalR с оптимизированными настройками и Redis backplane для масштабирования
var signalRBuilder = builder.Services.AddSignalR(options =>
{
    // Максимальный размер сообщения (по умолчанию 32KB, увеличиваем до 1MB для файлов)
    options.MaximumReceiveMessageSize = 1024 * 1024; // 1MB
    
    // Максимальный размер буфера для отправки (по умолчанию 32KB)
    options.MaximumParallelInvocationsPerClient = 1; // Ограничиваем параллельные вызовы для стабильности
    
    // Включаем сжатие сообщений (для больших сообщений)
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    
    // Таймауты
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30); // Таймаут клиента
    options.KeepAliveInterval = TimeSpan.FromSeconds(15); // Интервал keep-alive
    options.HandshakeTimeout = TimeSpan.FromSeconds(10); // Таймаут handshake
});

// Добавляем Redis backplane для масштабирования SignalR на несколько инстансов
if (cacheEnabled && !string.IsNullOrEmpty(redisConnectionString))
{
    signalRBuilder.AddStackExchangeRedis(redisConnectionString, options =>
    {
        options.Configuration.ChannelPrefix = "RehabCenter:SignalR:";
        options.Configuration.AbortOnConnectFail = false;
        options.Configuration.ConnectRetry = 3;
        options.Configuration.ConnectTimeout = 5000;
    });
}

// Hangfire - фоновые задачи и очереди с Redis storage для масштабирования
var hangfireEnabled = builder.Configuration.GetValue<bool>("Hangfire:Enabled", true);
if (hangfireEnabled)
{
    if (cacheEnabled && !string.IsNullOrEmpty(redisConnectionString))
    {
        // Используем Redis для Hangfire (лучше для масштабирования)
        builder.Services.AddHangfire(config =>
        {
            config.UseRedisStorage(redisConnectionString, new Hangfire.Redis.StackExchange.RedisStorageOptions
            {
                Prefix = "RehabCenter:Hangfire:",
                Db = 1, // Используем отдельную БД Redis для Hangfire
                SucceededListSize = 1000,
                DeletedListSize = 1000
            });
        });
    }
    else
    {
        // Fallback на PostgreSQL если Redis недоступен
        builder.Services.AddHangfire(config =>
            config.UsePostgreSqlStorage(
                builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string not found"),
                new Hangfire.PostgreSql.PostgreSqlStorageOptions()));
    }
    
    builder.Services.AddHangfireServer(options =>
    {
        options.WorkerCount = Environment.ProcessorCount * 5; // Оптимальное количество воркеров
        options.Queues = new[] { "default", "critical", "background", "reports" }; // Приоритетные очереди
        options.ServerTimeout = TimeSpan.FromMinutes(4);
        options.SchedulePollingInterval = TimeSpan.FromSeconds(15);
    });

    // Dead Letter Queue: Обработка failed jobs
    // Hangfire автоматически перемещает failed jobs в таблицу FailedJobs
    // Добавляем фоновую службу для обработки failed jobs
    builder.Services.AddHostedService<RehabCenter.API.Services.FailedJobsProcessorBackgroundService>();
}

// CAP + RabbitMQ для распределенной обработки событий и фоновых задач
var capEnabled = builder.Configuration.GetValue<bool>("CAP:Enabled", false);
var rabbitMqConnectionString = builder.Configuration.GetConnectionString("RabbitMQ");
if (capEnabled && !string.IsNullOrEmpty(rabbitMqConnectionString))
{
    builder.Services.AddCap(options =>
    {
        // PostgreSQL для хранения сообщений (Outbox Pattern)
        options.UsePostgreSql(builder.Configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string not found"));
        
        // RabbitMQ как message broker
        options.UseRabbitMQ(rabbitOptions =>
        {
            var uri = new Uri(rabbitMqConnectionString);
            rabbitOptions.HostName = uri.Host;
            rabbitOptions.Port = uri.Port > 0 ? uri.Port : 5672;
            rabbitOptions.UserName = uri.UserInfo.Split(':')[0];
            rabbitOptions.Password = uri.UserInfo.Split(':').Length > 1 ? uri.UserInfo.Split(':')[1] : "admin";
            rabbitOptions.VirtualHost = uri.AbsolutePath.TrimStart('/') == string.Empty ? "/" : uri.AbsolutePath;
        });
        
        // Dashboard для мониторинга (аналог Hangfire Dashboard)
        options.UseDashboard();
        
        // Retry policy
        options.FailedRetryCount = 3;
        options.FailedRetryInterval = 60; // секунд
        
        // Consumer threads
        options.ConsumerThreadCount = Environment.ProcessorCount * 2;
    });

    // Регистрируем CAP subscribers (периодические задачи)
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.AppointmentReminderSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.UpdateCourseStatusesSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.CleanupAuditLogsSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.CleanupNotificationsSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.GenerateDailyReportSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.CheckExpiringCertificatesSubscriber>();
    
    // Регистрируем CAP subscribers (реактивные события)
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.PatientCreatedSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.PatientUpdatedSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.AppointmentCreatedSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.AppointmentUpdatedSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.AppointmentCancelledSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.RehabilitationCourseCreatedSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.RehabilitationCourseUpdatedSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.RehabilitationCourseCompletedSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.StaffCreatedSubscriber>();
    builder.Services.AddScoped<RehabCenter.Application.Subscribers.StaffUpdatedSubscriber>();

    // Сервис для планирования периодических задач (замена Hangfire RecurringJobs)
    builder.Services.AddHostedService<RehabCenter.API.Services.ScheduledJobsService>();
}

// Prometheus Metrics (no-op registration to keep compatibility)
builder.Services.AddPrometheusMetrics();

// Health Checks
var healthChecksBuilder = builder.Services.AddHealthChecks()
    .AddCheck<RehabCenter.API.HealthChecks.DetailedHealthCheck>("detailed", tags: new[] { "ready", "db" })
    .AddNpgSql(
        builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found."),
        name: "postgresql",
        tags: new[] { "db", "sql", "postgresql" });

// Добавляем Redis health check только если Redis настроен
// Делаем его опциональным - не блокирует общий health check
if (!string.IsNullOrEmpty(redisConnectionString) && builder.Configuration.GetValue<bool>("Cache:Enabled", true))
{
    healthChecksBuilder.AddRedis(
        redisConnectionString,
        name: "redis",
        tags: new[] { "cache", "redis" },
        failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded); // Degraded вместо Unhealthy
}

// Добавляем RabbitMQ health check если CAP включен
if (capEnabled && !string.IsNullOrEmpty(rabbitMqConnectionString))
{
    try
    {
        var rabbitMqUri = new Uri(rabbitMqConnectionString);
        healthChecksBuilder.AddRabbitMQ(
            options =>
            {
                options.ConnectionUri = rabbitMqUri;
            },
            name: "rabbitmq",
            tags: new[] { "message-broker", "rabbitmq", "cap" },
            failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded);
    }
    catch (Exception ex)
    {
        var healthCheckLogger = builder.Services.BuildServiceProvider().GetService<ILogger<Program>>();
        healthCheckLogger?.LogWarning(ex, "Failed to configure RabbitMQ health check");
    }
}

// Rate Limiting для защиты от DDoS
// В .NET 10 используется новый API для Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
        
        // Исключаем health checks, metrics и другие служебные endpoints
        if (path.StartsWith("/health") || 
            path.StartsWith("/metrics") || 
            path.StartsWith("/swagger") ||
            path.StartsWith("/favicon.ico"))
        {
            return RateLimitPartition.GetNoLimiter("excluded");
        }
        
        // Исключаем SignalR hub endpoints (negotiate и hub connections)
        if (path.StartsWith("/hubs/") || path.Contains("/negotiate"))
        {
            return RateLimitPartition.GetNoLimiter("signalr-excluded");
        }
        
        // Для остальных запросов применяем rate limiting
        // Увеличенный лимит для нормальной работы приложения
        // Разные лимиты для аутентифицированных и анонимных пользователей
        var isAuthenticated = context.User?.Identity?.IsAuthenticated ?? false;
        var userIdentifier = isAuthenticated 
            ? context.User.Identity.Name ?? "unknown"
            : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var partitionKey = isAuthenticated 
            ? $"auth_{userIdentifier}"
            : $"anon_{userIdentifier}";
        
        // Создаем разные лимитеры для аутентифицированных и анонимных пользователей
        if (isAuthenticated)
        {
            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: partitionKey,
                factory: partition => new FixedWindowRateLimiterOptions
                {
                    // УВЕЛИЧЕНО ДЛЯ НАГРУЗОЧНОГО ТЕСТИРОВАНИЯ: 500 запросов в минуту для аутентифицированных пользователей
                    // Оригинал: 100
                    PermitLimit = 500,
                    Window = TimeSpan.FromMinutes(1),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 50
                });
        }
        else
        {
            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: partitionKey,
                factory: partition => new FixedWindowRateLimiterOptions
                {
                    // УВЕЛИЧЕНО ДЛЯ НАГРУЗОЧНОГО ТЕСТИРОВАНИЯ: 200 запросов в минуту для анонимных пользователей (вход в систему)
                    // Оригинал: 50
                    PermitLimit = 200,
                    Window = TimeSpan.FromMinutes(1),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 50
                });
        }
    });
    
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/json";
        
        var message = "Превышен лимит запросов. Пожалуйста, попробуйте позже.";
        var retryAfter = 60;
        
        await context.HttpContext.Response.WriteAsync(
            System.Text.Json.JsonSerializer.Serialize(new { message, retryAfter }),
            cancellationToken);
    };
});

// Controllers with JSON options
builder.Services.AddControllers(options =>
{
    // Регистрируем ModelBinder для автоматического преобразования DateTime в UTC
    options.ModelBinderProviders.Insert(0, new UtcDateTimeModelBinderProvider());
})
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.MaxDepth = 64; // Увеличена глубина для сложных объектов
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping; // Поддержка UTF-8
        // Enum сериализуются как числа (по умолчанию), что соответствует ожиданиям фронтенда
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // ApiBehaviorOptions не имеет RequestBodyLogLimit, это настраивается через FormOptions
    });

// Настройка лимитов для multipart/form-data (загрузка файлов)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 50 * 1024 * 1024; // 50MB
    options.ValueLengthLimit = 50 * 1024 * 1024;
    options.MultipartHeadersLengthLimit = 2048;
});

// API Versioning
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
});

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Базовая конфигурация для v1 (по умолчанию)
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "RehabCenter API",
        Version = "v1",
        Description = "API для системы управления реабилитационным центром. Полная документация всех endpoints с примерами запросов и ответов.",
        Contact = new OpenApiContact
        {
            Name = "RehabCenter",
            Email = "admin@rehabcenter.local"
        },
        License = new OpenApiLicense
        {
            Name = "Proprietary",
            Url = new Uri("https://rehabcenter.local")
        }
    });

    // Чтение XML комментариев для Swagger документации
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }

    // JWT Bearer Authorization
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header используя Bearer схему. Введите 'Bearer' [пробел] и затем ваш токен.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Сортировка endpoints по тегам
    options.TagActionsBy(api => new[] { api.GroupName ?? api.ActionDescriptor.RouteValues["controller"] ?? "Default" });
    options.DocInclusionPredicate((name, api) => true);
    
    // Использование полных имен типов для избежания конфликтов
    options.CustomSchemaIds(type => type.FullName);
});

var app = builder.Build();

// Graceful Shutdown: Настройка таймаутов для завершения запросов
var logger = app.Services.GetRequiredService<ILogger<Program>>();
app.Lifetime.ApplicationStopping.Register(() =>
{
    logger.LogInformation("Application is stopping. Graceful shutdown initiated. Waiting for ongoing requests to complete...");
    // Даем время на завершение текущих запросов (30 секунд)
    Thread.Sleep(TimeSpan.FromSeconds(30));
    logger.LogInformation("Graceful shutdown completed.");
});

// Swagger UI (включен во всех окружениях по требованию)
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "RehabCenter API v1");
});

// Middleware - Exception handling should be first
app.UseExceptionMiddleware();

// Security Headers middleware (должно быть рано для защиты всех ответов)
app.UseSecurityHeaders();

// Correlation ID middleware (должно быть рано для отслеживания всех запросов)
app.UseMiddleware<CorrelationIdMiddleware>();

// Structured Logging middleware (добавляет UserId, PatientId, TraceId в логи)
app.UseMiddleware<StructuredLoggingMiddleware>();

// Idempotency middleware (для предотвращения дублирования критических операций)
// Должен быть после Correlation ID, но до Performance Logging для правильного логирования
app.UseMiddleware<IdempotencyMiddleware>();

// Performance logging middleware
app.UsePerformanceLogging();

// Transaction monitoring middleware (мониторинг транзакций и deadlocks)
app.UseTransactionMonitoring();

// Response Compression (должно быть до UseRouting)
app.UseResponseCompression();

// Rate Limiting (должно быть до Routing)
app.UseRateLimiter();

// HTTPS Redirection (только для Production)
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
    app.UseHsts(); // HTTP Strict Transport Security
}

// Routing and CORS
app.UseRouting();
app.UseCors();

// Authentication and Authorization
app.UseAuthentication();
app.UseAuthorization();

// Audit logging after authorization
app.UseAuditMiddleware();

// Static Files для загрузок (аватары и т.д.)
// Авторизация для доступа к файлам (должно быть после UseAuthentication)
app.UseStaticFileAuth();

var uploadsPath = Path.Combine(builder.Environment.ContentRootPath, "uploads");
if (!Directory.Exists(uploadsPath))
    Directory.CreateDirectory(uploadsPath);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads"
});

// Health Checks - возвращаем детальную информацию о состоянии каждого компонента
// Настраиваем так, чтобы API считался здоровым, даже если Redis недоступен
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        
        // Определяем общий статус: Healthy если PostgreSQL работает, даже если Redis/RabbitMQ недоступны
        var overallStatus = Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Unhealthy;
        
        if (report.Entries.TryGetValue("postgresql", out var postgresqlEntry))
        {
            overallStatus = postgresqlEntry.Status == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy
                ? Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy
                : postgresqlEntry.Status;
        }
        
        // RabbitMQ и Redis - опциональные, не влияют на общий статус если они Degraded
        if (report.Entries.TryGetValue("rabbitmq", out var rabbitmqEntry))
        {
            if (overallStatus == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy && 
                rabbitmqEntry.Status == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded)
            {
                // RabbitMQ недоступен, но PostgreSQL работает - система Degraded, но работает
                overallStatus = Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded;
            }
        }
        
        var result = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = overallStatus.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                exception = e.Value.Exception?.Message,
                duration = e.Value.Duration.TotalMilliseconds
            })
        });
        
        // Устанавливаем HTTP статус код на основе общего статуса
        // Healthy или Degraded = 200 OK, только Unhealthy = 503
        context.Response.StatusCode = overallStatus == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy 
            ? 200 
            : overallStatus == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded 
                ? 200 // Degraded не блокирует API
                : 503;
        
        await context.Response.WriteAsync(result);
    }
});

// Readiness probe - checks if the application is ready to serve traffic
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = (check) => check.Tags.Contains("ready") || check.Tags.Contains("db"),
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description
            })
        });
        await context.Response.WriteAsync(result);
    }
});

// Liveness probe - checks if the application is alive (basic check)
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = (_) => false, // No checks, just returns 200 OK if app is running
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync("{\"status\":\"Healthy\"}");
    }
});

// Prometheus Metrics Endpoint
app.UseMetricServer();
app.UseHttpMetrics();

// SignalR Hubs - авторизация обрабатывается через JWT в query string для SignalR
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapHub<ScheduleHub>("/hubs/schedule");
app.MapHub<StaffStatusHub>("/hubs/staff-status");
app.MapHub<MessagesHub>("/hubs/messages");
app.MapHub<DocumentCollaborationHub>("/hubs/document-collaboration");

// Hangfire Dashboard (только для администраторов)
if (hangfireEnabled)
{
    app.MapHangfireDashboard("/hangfire", new Hangfire.DashboardOptions
    {
        Authorization = new[] { new RehabCenter.API.Filters.HangfireAuthorizationFilter() },
        IsReadOnlyFunc = (DashboardContext context) => false,
        StatsPollingInterval = 2000
    });
}

// CAP Dashboard доступен через /cap (настроен в AddCap)
// Ничего дополнительного настраивать не требуется

// Controllers
app.MapControllers();

// Database Initialization (Blocking with Retry Policy)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var initLogger = services.GetRequiredService<ILogger<Program>>();
    
    int maxRetries = 5;
    int delaySeconds = 3;
    
    for (int attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            initLogger.LogInformation($"Attempting database connection (Attempt {attempt}/{maxRetries})...");
            
            var context = services.GetRequiredService<RehabCenterDbContext>();
            
            if (await context.Database.CanConnectAsync())
            {
                initLogger.LogInformation("Database connection established successfully.");
                
                // DB bootstrap strategy (manual override): ensure full schema exists without EF migrations.
                // This avoids legacy migrations that reference old table names/schemas.
                var dbInitStrategy = services.GetRequiredService<IConfiguration>()["DB_INIT_STRATEGY"] ?? "manual";
                if (string.Equals(dbInitStrategy, "ensure_created", StringComparison.OrdinalIgnoreCase))
                {
                    initLogger.LogInformation("DB_INIT_STRATEGY=ensure_created → creating schemas + EnsureCreated()");

                    // Required extensions (PostgreSQL)
                    // Ensure pgcrypto functions are created in public schema so gen_random_bytes(...) is always resolvable.
                    await context.Database.ExecuteSqlRawAsync(@"
DROP EXTENSION IF EXISTS pgcrypto CASCADE;
CREATE EXTENSION IF NOT EXISTS pgcrypto WITH SCHEMA public;
");
                    
                    // Ensure required schemas exist (EnsureCreated does not reliably create schemas for PostgreSQL)
                    await context.Database.ExecuteSqlRawAsync(@"
CREATE SCHEMA IF NOT EXISTS identity;
CREATE SCHEMA IF NOT EXISTS patient;
CREATE SCHEMA IF NOT EXISTS clinical;
CREATE SCHEMA IF NOT EXISTS rehab;
CREATE SCHEMA IF NOT EXISTS scheduling;
CREATE SCHEMA IF NOT EXISTS staff;
CREATE SCHEMA IF NOT EXISTS system;
CREATE SCHEMA IF NOT EXISTS dictionaries;
CREATE SCHEMA IF NOT EXISTS quality;
CREATE SCHEMA IF NOT EXISTS mobile;
CREATE SCHEMA IF NOT EXISTS social;
CREATE SCHEMA IF NOT EXISTS messaging;
CREATE SCHEMA IF NOT EXISTS cap;
");

                    await context.Database.EnsureCreatedAsync();

                    // Create stubs for materialized view refresh functions (so background services don't error)
                    await context.Database.ExecuteSqlRawAsync(@"
CREATE OR REPLACE FUNCTION public.refresh_schedule_view()
RETURNS void
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN;
END;
$$;

CREATE OR REPLACE FUNCTION public.refresh_dashboard_stats()
RETURNS void
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN;
END;
$$;
");

                    initLogger.LogInformation("✅ EnsureCreated completed");
                }
                else
                {
                    // IMPORTANT: EF Core migrations are intentionally DISABLED during modular-monolith schema refactoring.
                    initLogger.LogInformation("⚠️ Skipping EF Core migrations (Modular Monolith / manual schema mode)");
                }
                
                // initLogger.LogInformation("Starting Schema Repair...");
                // var schemaRepair = services.GetRequiredService<RehabCenter.Infrastructure.Persistence.SchemaRepairService>();
                // await schemaRepair.RepairSchemaAsync();
                
                // Initializing Data (Roles, Users, etc.)
                var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
                var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
                var loggerFactory = services.GetRequiredService<ILoggerFactory>();
                var environment = services.GetRequiredService<IWebHostEnvironment>();

                // Определяем путь к SQL миграциям
                var migrationsPath = Path.Combine(environment.ContentRootPath, "..", "RehabCenter.Infrastructure", "Migrations");
                
                if (!Directory.Exists(migrationsPath))
                {
                    migrationsPath = Path.Combine("/app", "src", "RehabCenter.Infrastructure", "Migrations");
                    if (!Directory.Exists(migrationsPath))
                    {
                        migrationsPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "RehabCenter.Infrastructure", "Migrations");
                    }
                }

                if (Directory.Exists(migrationsPath))
                {
                    migrationsPath = Path.GetFullPath(migrationsPath);
                }
                else
                {
                    migrationsPath = null;
                }

                await DbInitializer.InitializeAsync(context, userManager, roleManager, loggerFactory, migrationsPath);
                
                // V4.0: Автоматический запуск Smart Templates Seeder (если шаблонов еще нет)
                try
                {
                    var smartTemplatesSeeder = services.GetService<RehabCenter.API.Data.SmartTemplatesSeeder>();
                    if (smartTemplatesSeeder != null)
                    {
                        var existingTemplates = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(
                            context.Set<RehabCenter.Core.Entities.Clinical.DocTemplate>()
                                .Where(t => !t.IsDeleted));
                        
                        if (existingTemplates == 0)
                        {
                            initLogger.LogInformation("Запуск автоматического создания шаблонов умных осмотров...");
                            await smartTemplatesSeeder.SeedAsync();
                            initLogger.LogInformation("✅ Шаблоны умных осмотров успешно созданы!");
                        }
                        else
                        {
                            initLogger.LogInformation("Шаблоны умных осмотров уже существуют (пропуск seeder'а)");
                        }
                    }
                }
                catch (Exception seederEx)
                {
                    initLogger.LogWarning(seederEx, "Не удалось автоматически создать шаблоны умных осмотров. Можно создать вручную через POST /api/seed/smart-templates");
                }
                
                // V4.0: Автоматический запуск Clinical Data Seeder (если данных еще нет)
                try
                {
                    var clinicalDataSeeder = services.GetService<RehabCenter.API.Data.ClinicalDataSeeder>();
                    if (clinicalDataSeeder != null)
                    {
                        var existingObservations = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(
                            context.Set<RehabCenter.Core.Entities.Clinical.ClinicalObservation>()
                                .Where(o => !o.IsDeleted));
                        
                        if (existingObservations == 0)
                        {
                            initLogger.LogInformation("Запуск автоматического создания клинических тестовых данных...");
                            await clinicalDataSeeder.SeedStrokeRehabilitationScenarioAsync();
                            initLogger.LogInformation("✅ Клинические тестовые данные успешно созданы!");
                        }
                        else
                        {
                            initLogger.LogInformation("Клинические тестовые данные уже существуют (пропуск seeder'а)");
                        }
                    }
                }
                catch (Exception seederEx)
                {
                    initLogger.LogWarning(seederEx, "Не удалось автоматически создать клинические тестовые данные. Можно создать вручную через POST /api/seed/clinical-demo");
                }
                
                // Event Sourcing: Загрузка устаревших данных курсов реабилитации
                try
                {
                    var legacyRehabSeeder = services.GetService<RehabCenter.API.Data.LegacyRehabDataSeeder>();
                    if (legacyRehabSeeder != null)
                    {
                        initLogger.LogInformation("Запуск загрузки устаревших данных курсов реабилитации в Event Sourcing...");
                        await legacyRehabSeeder.SeedLegacyDataAsync();
                        initLogger.LogInformation("✅ Загрузка устаревших данных курсов реабилитации завершена!");
                    }
                }
                catch (Exception seederEx)
                {
                    initLogger.LogWarning(seederEx, "Не удалось загрузить устаревшие данные курсов реабилитации в Event Sourcing");
                }
                
                initLogger.LogInformation("Database initialization completed successfully.");
                break; // Success
            }
            else
            {
                initLogger.LogWarning($"Database not ready yet. Retrying in {delaySeconds}s...");
            }
        }
        catch (Exception ex)
        {
            initLogger.LogError(ex, $"Database initialization failed on attempt {attempt}.");
            
            if (attempt == maxRetries)
            {
                initLogger.LogCritical(ex, "All database connection attempts failed. Terminating application.");
                throw; // Stop container
            }
        }
        
        if (attempt < maxRetries)
            await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
    }
}

// ✅ Регистрируем StartupTimer для мониторинга времени запуска
try
{
    var startupTimer = app.Services.GetRequiredService<RehabCenter.API.Services.StartupTimer>();
    await startupTimer.StartAsync(CancellationToken.None);
}
catch (Exception ex)
{
    var startupLogger = app.Services.GetRequiredService<ILogger<Program>>();
    startupLogger.LogWarning(ex, "Не удалось запустить StartupTimer");
}

app.Run();

public partial class Program { }
