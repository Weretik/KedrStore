using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IntegrationTests.Platform.Errors;

/// <summary>
/// The CSRF check of cookie sessions answers ProblemDetails like every other error, whatever the client accepts. It
/// runs before authentication, so the real pipeline needs no database here.
/// </summary>
public sealed class CookieCsrfProblemTests
{
    [Theory]
    [InlineData("application/json")]
    [InlineData("text/html")]
    public async Task SessionWithoutCsrfHeader_Answers400ProblemDetailsWithCode(string accept)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:Default", "Host=localhost;Database=validation;Username=x;Password=x");
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/cookie/logout");
        request.Headers.Add("Cookie", "__Host-kedr.session=stale");
        request.Headers.Add("Accept", accept);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("invalid_csrf_token", json.RootElement.GetProperty("code").GetString());
        Assert.Equal("Сесія застаріла, оновіть сторінку.", json.RootElement.GetProperty("detail").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
    }
}
