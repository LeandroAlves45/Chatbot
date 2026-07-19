using Application.UseCases;
using Application.Validators;
using Application.Abstractions;
using Application.Common;
using Domain.Interfaces;
using Infrastructure.Caching;
using Infrastructure.Database;
using Infrastructure.ExternalServices;
using Infrastructure.Repositories;
using FluentValidation;
using WebApi.Middleware;
using WebApi.Endpoints;
using WebApi.Health;
using Microsoft.EntityFrameworkCore;
using Serilog;
using StackExchange.Redis;

// --- Serilog: Configurar antes de construir a app ---
// (bootstrap logger: garante que há logs mesmo se o arranque falhar antes do host completo)
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);


    // Serilog lê a configuração do appsettings (Serilog:MinimumLevel, etc..)
    builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .WriteTo.Console();
    });

    // --- Connection String: Configura o PostgreSQL ---
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrEmpty(connectionString))
    {
        Log.Fatal("Connection string 'DefaultConnection' not found");
        return;
    }

    // --- EF Core + PostgreSQL ---
    builder.Services.AddDbContext<ChatbotDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

    // --- Redis Cache: Configura a ligação ao Redis ---
    var redisConnectionString = builder.Configuration.GetConnectionString("Redis");

    if (string.IsNullOrWhiteSpace(redisConnectionString))
    {
        Log.Warning("Redis is not configured. Cache is disabled");
        builder.Services.AddSingleton<ICacheService, NoOpCacheService>();
    }
    else
    {
        var redisOptions = ConfigurationOptions.Parse(redisConnectionString);

        // A aplicação pode arrancar mesmo que o Redis configurado
        // esteja temporariamente indisponível.
        redisOptions.AbortOnConnectFail = false;

        var multiplexer = await ConnectionMultiplexer.ConnectAsync(redisOptions);
        builder.Services.AddSingleton<IConnectionMultiplexer>(multiplexer);
        builder.Services.AddSingleton<ICacheService, RedisCacheService>();
    }

    // --- CORS ---
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:5173"];

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowFrontend", policy =>
        {
            policy.WithOrigins(allowedOrigins);
            policy.AllowAnyMethod();
            policy.AllowAnyHeader();
        });
    });

    // --- DI Services ---

    // Repositórios: uma instância por pedido HTTP (Scoped)
    builder.Services.AddScoped<IConversationRepository, ConversationRepository>();
    builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
    builder.Services.AddScoped<IImageStorageService, LocalImageStorageService>();
    builder.Services.AddScoped<IHealthStatusService, HealthStatusService>();

    // Serviço Externo: sem estado, entre pedidos, pode ser Scoped também
    builder.Services.AddScoped<IAnthropicService, AnthropicService>();

    // UseCases: Scoped, dependem dos repositórios acima
    builder.Services.AddScoped<CreateConversationUseCase>();
    builder.Services.AddScoped<SendMessageUseCase>();
    builder.Services.AddScoped<GetConversationsUseCase>();
    builder.Services.AddScoped<GetMessagesUseCase>();
    builder.Services.AddScoped<RenameConversationUseCase>();
    builder.Services.AddScoped<DeleteConversationUseCase>();

    // FluentValidation: valida os requests antes de chegar ao UseCase
    builder.Services.AddValidatorsFromAssemblyContaining<CreateConversationRequestValidator>();
    builder.Services.AddValidatorsFromAssemblyContaining<SendMessageRequestValidator>();
    builder.Services.AddValidatorsFromAssemblyContaining<RenameConversationRequestValidator>();

    // --- Swagger: gera a spec OpenAPI e a UI interativa para testar os endpoints ---
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new()
        {
            Title = "Chatbot API",
            Version = "v1"
        });
    });

    var app = builder.Build();

    // --- Migrations: em produção aplica migrations pendentes no arranque ---
    if (app.Environment.IsProduction())
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ChatbotDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    // --- Middleware pipeline ---
    app.UseMiddleware<ErrorHandlingMiddleware>();
    app.UseSerilogRequestLogging();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();

        // Swagger UI só em Development — nunca expor a documentação da API em produção
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Chatbot API v1");
        });
    }

    app.UseCors("AllowFrontend");

    // --- Static Files: serviço de ficheiros estáticos para imagens anexadas ---
    app.UseStaticFiles();

    // --- API Routes ---
    app.MapConversationEndpoints();

    app.MapGet("/health", async (IHealthStatusService healthStatusService, CancellationToken cancellationToken) =>
    {
        var healthStatus = await healthStatusService.GetHealthStatusAsync(cancellationToken);

        if (!healthStatus.IsDatabaseConnected)
            return Results.Problem(
                detail: "Database connection failed",
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Database Unavailable"
            );

        var cache = healthStatus.Cache switch
        {
            CacheHealthStatus.Connected => "connected",
            CacheHealthStatus.Unavailable => "unavailable",
            CacheHealthStatus.Disabled => "disabled",
            _ => throw new InvalidOperationException(
                "Unknown cache health status"
            )
        };
        var status = healthStatus.Cache == CacheHealthStatus.Connected ? "healthy" : "degraded";

        return Results.Ok(new
        {
            status,
            database = "connected",
            cache,
            timestamp = DateTime.UtcNow
        });
    })
    .WithName("Health")
    .WithTags("Health");


    app.UseHttpsRedirection();

    // Logger de que a app está a correr
    Log.Information("Starting web application...");

    app.Run();
}
catch (Exception ex)
{
    // APANHA qualquer excepção COMO ex e REGISTA log fatal
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    // FECHA e FLUSHA o logger (garante que todos os logs são escritos)
    Log.CloseAndFlush();
}

/// <summary>
/// Expõe o entry point aos testes de integração.
/// </summary>
public partial class Program
{
}
