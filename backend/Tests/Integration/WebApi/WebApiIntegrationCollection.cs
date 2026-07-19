namespace Tests.Integration.WebApi;

/// <summary>
/// Serializa os testes que arrancam a aplicação porque o bootstrap do Serilog usa
/// estado global e não permite construir dois hosts em simultâneo no mesmo processo.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WebApiIntegrationCollection
{
    public const string Name = "WebApi integration";
}
