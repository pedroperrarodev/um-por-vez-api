namespace UmPorVez.Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => new HealthResponse("ok"))
            .WithTags("Health")
            .WithSummary("Diz se a API está no ar");
    }
}

public sealed record HealthResponse(string Status);
