using System.Net;

namespace UmPorVez.IntegrationTests;

public sealed class DocumentationTests
{
    [Theory]
    [InlineData("Development", "/scalar/", HttpStatusCode.OK)]
    [InlineData("Development", "/openapi/v1.json", HttpStatusCode.OK)]
    [InlineData("Production", "/scalar/", HttpStatusCode.NotFound)]
    [InlineData("Production", "/openapi/v1.json", HttpStatusCode.NotFound)]
    public async Task Documentation_is_only_available_in_development(string environment, string path, HttpStatusCode expected)
    {
        await using var factory = new ApiFactory(environment);

        var response = await factory.CreateClient().GetAsync(path);

        Assert.Equal(expected, response.StatusCode);
    }
}
