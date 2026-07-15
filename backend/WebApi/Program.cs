using FluentValidation;
using Infrastructure.Database;
using Domain.Interfaces;
using WebApi.Middleware;
using WebApi.Endpoints;
using Application.UseCases;
using Application.Validators;
using Infrastructure.Repositories;
using Infrastructure.ExternalServices;
using Microsoft.EntityFrameworkCore;
using Serilog;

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

    // --- Connection String ---
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrEmpty(connectionString))
    {
        Log.Fatal("Connection string 'DefaultConnection' not found");
        return;
    }

    // --- EF Core + PostgreSQL ---
    builder.Services.AddDbContext<ChatbotDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

    // --- TODO: CORS: preparado para frontend futuro (Sprint 1) ---
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowFrontend", policy =>
        {
            policy.WithOrigins("http://localhost:5173", "https://localhost:5173");
            policy.AllowAnyMethod();
            policy.AllowAnyHeader();
        });
    });

    // --- DI Services ---

    // Repositórios: uma instância por pedido HTTP (Scoped)
    builder.Services.AddScoped<IConversationRepository, ConversationRepository>();
    builder.Services.AddScoped<IMessageRepository, MessageRepository>();
    builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
    builder.Services.AddScoped<IImageStorageService, LocalImageStorageService>();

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

    // --- Health endpoint ---
    app.MapGet("/health", async (ChatbotDbContext db, CancellationToken cancellationToken) =>
    {
        // Realiza um teste leve verificando apenas a conectividade de rede com o servidor
        bool canConnect = await db.Database.CanConnectAsync(cancellationToken);

        if (!canConnect)
        {
            return Results.Problem(
                detail: "Database unavailable",
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Database Unavailable"
            );
        }

        return Results.Ok(new
        {
            Status = "healthy",
            Database = "connected",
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
