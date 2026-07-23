using Application.UseCases;
using Application.Validators;
using Application.Abstractions;
using Application.Common;
using Domain.Constants;
using Domain.Interfaces;
using Infrastructure.Caching;
using Infrastructure.Database;
using Infrastructure.ExternalServices;
using Infrastructure.Repositories;
using WebApi.Middleware;
using WebApi.Endpoints;
using WebApi.Health;
using WebApi.Authentication;
using WebApi.RateLimiting;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;
using StackExchange.Redis;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;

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

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'DefaultConnection' not found."
        );
    }

    var anthropicApiKey = builder.Configuration["ANTHROPIC_API_KEY"];
    if (string.IsNullOrWhiteSpace(anthropicApiKey))
    {
        throw new InvalidOperationException(
            "ANTHROPIC_API_KEY not configured."
        );
    }

    builder.Services.AddDbContext<ChatbotDbContext>(options =>
        options.UseNpgsql(connectionString));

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

    // Limita o body multipart antes de o ficheiro chegar à validação da Application.
    // A margem adicional permite os headers e boundaries próprios do formato multipart.
    builder.Services.Configure<FormOptions>(options =>
    {
        const long MultipartOverheadAllowance = 1 * 1024 * 1024;

        options.MultipartBodyLengthLimit =
            ImageAttachmentRules.MaxSizeInBytes + MultipartOverheadAllowance;
        options.ValueLengthLimit = 16 * 1024;
        options.MultipartHeadersLengthLimit = 16 * 1024;
    });

    // --- DI Services ---

    // Repositórios: uma instância por pedido HTTP (Scoped)
    builder.Services.AddScoped<IConversationRepository, ConversationRepository>();
    builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
    builder.Services.AddScoped<IHealthStatusService, HealthStatusService>();
    builder.Services.AddScoped<IAttachmentRepository, AttachmentRepository>();

    // Validação de conteúdo
    builder.Services.AddScoped<IImageContentValidator, ImageContentValidator>();

    builder.Services.AddSingleton<IStreamingConcurrencyGate, StreamingConcurrencyGate>();
    builder.Services.AddScoped<IAnthropicService, AnthropicService>();
    builder.Services
        .AddHttpClient<IImageStorageService, SupabaseImageStorageService>(
            (serviceProvider, client) =>
            {
                var options = serviceProvider
                    .GetRequiredService<IOptions<SupabaseStorageOptions>>()
                    .Value;
                client.BaseAddress = new Uri(
                    $"{options.SupabaseUrl.TrimEnd('/')}/"
                );
                client.Timeout = TimeSpan.FromSeconds(30);
            }
        );

    // UseCases: Scoped, dependem dos repositórios acima
    builder.Services.AddScoped<CreateConversationUseCase>();
    builder.Services.AddScoped<SendMessageUseCase>();
    builder.Services.AddScoped<GetConversationsUseCase>();
    builder.Services.AddScoped<GetMessagesUseCase>();
    builder.Services.AddScoped<RenameConversationUseCase>();
    builder.Services.AddScoped<DeleteConversationUseCase>();
    builder.Services.AddScoped<UploadAttachmentUseCase>();
    builder.Services.AddScoped<GetAttachmentContentUseCase>();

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

    // --- Autenticação JWT: valida o token JWT do Supabase ---
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        // O Render termina TLS no proxy. Estes headers permitem que o ASP.NET Core
        // reconheça o protocolo HTTPS original e evite redirects incorretos.
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });

    builder.Services
        .AddOptions<SupabaseAuthenticationOptions>()
        .BindConfiguration(SupabaseAuthenticationOptions.SectionName)
        .Validate(
            options =>
                Uri.TryCreate(options.SupabaseUrl, UriKind.Absolute, out var uri) &&
                uri.Scheme == Uri.UriSchemeHttps,
            "Authentication:SupabaseUrl must be a valid HTTPS URL"
        )
        .Validate(
            options => Guid.TryParse(options.AllowedUserId, out _),
            "Authentication:AllowedUserId must be a valid Supabase user ID (UUID)"
        )
        .ValidateOnStart();

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer();

    builder.Services
        .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
        .Configure<IOptions<SupabaseAuthenticationOptions>>(
            (jwtOptions, authenticationOptions) =>
            {
                var settings = authenticationOptions.Value;
                var issuer = $"{settings.SupabaseUrl.TrimEnd('/')}/auth/v1";

                jwtOptions.Authority = issuer;
                jwtOptions.Audience = "authenticated";
                jwtOptions.RequireHttpsMetadata = true;

                // O Supabase emite o nome JWT original. Desativar o mapping permite que a
                // policy procure diretamente o claim "sub" recebido no access token.
                jwtOptions.MapInboundClaims = false;

                jwtOptions.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = "authenticated",
                    ValidateLifetime = true,
                    RequireExpirationTime = true,

                    // Uma tolerância curta evita rejeições causadas apenas por pequenas
                    // diferenças de relógio entre a aplicação e o emissor do token.
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                };
            });

    builder.Services.AddAuthorization();

    // --- Supabase Authentication: valida a configuração e expõe a policy de autorização ---
    builder.Services
        .AddOptions<AuthorizationOptions>()
        .Configure<IOptions<SupabaseAuthenticationOptions>>(
            (authorizationOptions, authenticationOptions) =>
            {
                authorizationOptions.AddPolicy("AllowedUser", policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireClaim(
                        JwtRegisteredClaimNames.Sub,
                        authenticationOptions.Value.AllowedUserId
                    );
                });
            });

    // --- Supabase Storage: valida a configuração e expõe o serviço de armazenamento de anexos ---
    builder.Services
        .AddOptions<SupabaseStorageOptions>()
        .BindConfiguration(SupabaseStorageOptions.SectionName)
        .Validate(
            options =>
                Uri.TryCreate(options.SupabaseUrl, UriKind.Absolute, out var uri) &&
                uri.Scheme == Uri.UriSchemeHttps,
            "Storage:SupabaseUrl must be a valid HTTPS URL"
        )
        .Validate(
            options => !string.IsNullOrWhiteSpace(options.SecretKey),
            "Storage:SecretKey is required"
        )
        .Validate(
            options => !string.IsNullOrWhiteSpace(options.Bucket),
            "Storage:Bucket is required"
        )
        .ValidateOnStart();

    // --- Rate Limiting: configura políticas de limitação de taxa para os endpoints ---
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.OnRejected = async (context, cancellationToken) =>
        {
            if (context.Lease.TryGetMetadata(
                MetadataName.RetryAfter,
                out var retryAfter
            ))
            {
                context.HttpContext.Response.Headers["Retry-After"] =
                    Math.Ceiling(retryAfter.TotalSeconds).ToString(
                        System.Globalization.CultureInfo.InvariantCulture
                    );
            }
            else
            {
                // Alguns limiters não expõem RetryAfter na lease rejeitada.
                // O cliente continua a precisar de uma indicação estável de backoff.
                context.HttpContext.Response.Headers["Retry-After"] = "60";
            }

            await context.HttpContext.Response.WriteAsJsonAsync(
                new
                {
                    error = new
                    {
                        code = "rate_limited",
                        message = "Too many requests. Please try again later."
                    }
                },
                cancellationToken
            );
        };

        options.AddPolicy(RateLimitPolicies.Anthropic, httpContext =>
            RateLimitPartition.GetSlidingWindowLimiter(
                GetRateLimitKey(httpContext),
                _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    AutoReplenishment = true
                }
            )
        );

        options.AddPolicy(RateLimitPolicies.Attachments, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                GetRateLimitKey(httpContext),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 20,
                    Window = TimeSpan.FromMinutes(5),
                    QueueLimit = 0,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    AutoReplenishment = true
                }
            )
        );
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
    app.UseForwardedHeaders(); // necessário para reconhecer o protocolo HTTPS original quando atrás de proxy (Render)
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

    app.UseHttpsRedirection();
    app.UseCors("AllowFrontend");

    // --- Autenticação e Autorização ---
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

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
    .AllowAnonymous()
    .WithName("Health")
    .WithTags("Health");

    // Logger de que a app está a correr
    Log.Information("Starting web application...");

    static string GetRateLimitKey(HttpContext httpContext)
    {
        var subject = httpContext.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!string.IsNullOrWhiteSpace(subject))
            return $"user:{subject}";

        return $"ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
    }

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    // Regista a falha, mas preserva a exceção original para que o processo e os testes
    // consigam identificar a causa real do erro de arranque.
    // HostAbortedException é lançada internamente pelo WebApplicationFactory (testes de
    // integração) para parar a app logo após builder.Build(), sem chegar a app.Run().
    // Se for apanhada aqui, o sinal perde-se e o host de testes nunca é construído.
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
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
