using BuildingBlocks.Api.Results;
using Identity.Api.Endpoints.Auth;
using Identity.Infrastructure.DependencyInjection;
using Identity.Infrastructure.Sessions;
using Microsoft.Extensions.Options;
using Identity.Api.Endpoints.Auth.Shared;
using Identity.Infrastructure.Sessions.Options;

namespace Host.Api.Security.Csrf;

/// <summary>
/// Protects browser cookie sessions from cross-site requests: a request that carries the session cookie
/// and changes state must send the CSRF header equal to the CSRF cookie. Mobile bearer requests are exempt.
/// </summary>
public sealed class CookieCsrfMiddleware(
    RequestDelegate next,
    SessionCookieWriter cookies,
    IOptions<IdentityCookieSessionOptions> cookieSessionOptions)
{
    // Login must work even when a stale session cookie is still in the browser; SameSite=Lax covers it.
    private static readonly PathString CookieLoginPath = "/api/auth/cookie/login";

    private readonly string _sessionCookieName = cookieSessionOptions.Value.CookieName;

    public Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        if (IdentityAuthenticationExtensions.IsBearerRequest(request) || !request.Cookies.ContainsKey(_sessionCookieName))
        {
            return next(context);
        }

        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method))
        {
            // The CSRF cookie has a fixed lifetime while the session slides; reissue it when it is gone.
            cookies.EnsureCsrfToken(request, context.Response);
            return next(context);
        }

        if (request.Path.Equals(CookieLoginPath, StringComparison.OrdinalIgnoreCase) || cookies.HasValidCsrfToken(request))
        {
            return next(context);
        }

        var problem = ResultProblems.Create(context, StatusCodes.Status400BadRequest, ProblemCodes.InvalidCsrfToken,
            "Сесія застаріла, оновіть сторінку.");
        return Results.Problem(problem).ExecuteAsync(context);
    }
}
