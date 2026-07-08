# Security Conventions

## API Key Management

Anthropic API Key nunca em frontend. Sempre em backend como environment variable.

.env local (nunca commitado):
ANTHROPIC_API_KEY=sk-ant-...

Program.cs:
var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");

Render dashboard: adicionar secret em Environment Variables. Vercel: adicionar em Settings > Environment Variables. Railway: adicionar em Variables. Secrets nunca em logs.

## Input Validation

Fluent Validation em Application layer antes de usar dados.

public class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
  public SendMessageRequestValidator()
  {
    RuleFor(x => x.Content)
      .NotEmpty().WithMessage("Message cannot be empty")
      .MaximumLength(10000).WithMessage("Message too long")
      .Matches(@"^[\p{L}\p{N}\s.,!?'\"\\-]*$").WithMessage("Invalid characters");
  }
}

Validação previne SQL injection, XSS e outras attacks via input malicioso.

## CORS Configuration

Frontend em Vercel. Backend em Render. CORS restringir ao origin específico.

builder.Services.AddCors(options =>
{
  options.AddPolicy("AllowFrontend", policy =>
  {
    policy.WithOrigins("https://example.vercel.app")
      .AllowAnyMethod()
      .AllowAnyHeader();
  });
});

app.UseCors("AllowFrontend");

Em development: permitir http://localhost:5173 também.

## Error Handling

Nunca retornar stack traces ao cliente. Genéricos.

Seguro (cliente):
{
  "error": "Failed to process request"
}

Inseguro (cliente):
{
  "error": "NullReferenceException at line 42 in AnthropicService.cs"
}

Logs capturam detalhes. Frontend não vê internals.

## HTTPS

Render e Vercel forçam HTTPS. No ambiente de desenvolvimento apenas local. Produção: sempre HTTPS.

## Rate Limiting

X-Forwarded-For para IP real atrás de proxy.

app.UseRateLimiter(options =>
{
  options.AddSlidingWindowLimiter("default", policy =>
  {
    policy.Window = TimeSpan.FromMinutes(1);
    policy.PermitLimit = 100;
    policy.QueueLimit = 10;
  });
});

Limite por IP ou utilizador (futuro). Protege da API da Anthropic ser chamada excessivamente.

## Database Security

Strings de conexão em environment variables, nunca hardcoded.

var connection = configuration.GetConnectionString("DefaultConnection");

Migrations controladas. Passwords não em logs. Backups encriptados (Neon).

## Logging Strategy

Estruturado com contexto. Nunca senhas, tokens ou dados sensíveis.

_logger.LogInformation("User {UserId} created conversation {ConversationId}", userId, conversationId);

Evitar:
_logger.LogInformation($"API Key is {apiKey}");

## Frontend Security

API Key nunca em localStorage, sessionStorage ou cookies. Se precisar token, gerado pelo backend (futuro).

Validação client side para UX. Validação server side obrigatória.

## Dependency Updates

npm audit regularly. dotnet outdated para packages desatualizado. Atualizar quando há security patches.

## Environment Configuration

Development: Logging verboso. Rate limiting relaxado. Debug info disponível.

Production: Logging estruturado. Rate limiting apertado. Debug info desabilitado. HTTPS obrigatório.

## API Key Rotation

Futuro: suporte a múltiplas keys. Rollover sem downtime. Revogação imediata se comprometida.

## Summary

Segurança em camadas. Input validation. Error hiding. Secret management. Rate limiting. HTTPS. Logging seguro. Atualizações regulares.
