using System.Net;
using System.Net.Http.Json;
using UmPorVez.Api.Endpoints;

namespace UmPorVez.IntegrationTests;

//a documentação da API só aparece em desenvolvimento, em prod fica escondida.
public sealed class HealthTests
{
    [Fact]
    public async Task Health_returns_ok()
    {
        await using var factory = new ApiFactory();

        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new HealthResponse("ok"), await response.Content.ReadFromJsonAsync<HealthResponse>());
    }
}
