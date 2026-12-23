using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace UmPorVez.IntegrationTests;

public sealed class ErrorTests
{
    [Fact]
    public async Task Unknown_route_returns_problem_details()
    {
        await using var factory = new ApiFactory();

        var response = await factory.CreateClient().GetAsync("/nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Unexpected_error_returns_problem_details_without_leaking_the_exception()
    {
        await using var factory = new ApiFactory("Production");
        var client = factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddSingleton<IStartupFilter, ThrowingRoute>()))
            .CreateClient();

        var response = await client.GetAsync(ThrowingRoute.Path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain(ThrowingRoute.Message, body);
        Assert.DoesNotContain(nameof(ThrowingRoute), body);
    }

    private sealed class ThrowingRoute : IStartupFilter
    {
        public const string Path = "/__throw";
        public const string Message = "detalhe interno";

        // NOTE: entra depois do pipeline da API; antes dele, o UseExceptionHandler não pegaria o erro.
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map(Path, branch => branch.Run(_ => throw new InvalidOperationException(Message)));
        };
    }
}
