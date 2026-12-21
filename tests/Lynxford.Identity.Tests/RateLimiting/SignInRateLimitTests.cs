using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Lynxford.Identity.Tests.Model;

namespace Lynxford.Identity.Tests.RateLimiting;

public class SignInRateLimitTests
{
    [Fact]
    public async Task One_ip_gets_429_past_its_limit_while_another_ip_still_signs_in()
    {
        await using var app = CreateApp(requestsPerIp: 2);
        await app.StartAsync();
        using var client = app.GetTestClient();

        var first = await SignInFromAsync(client, "10.0.0.1");
        var second = await SignInFromAsync(client, "10.0.0.1");
        var third = await SignInFromAsync(client, "10.0.0.1");
        var otherIp = await SignInFromAsync(client, "10.0.0.2");

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests, HttpStatusCode.OK],
            [first, second, third, otherIp]);
    }

    private static WebApplication CreateApp(int requestsPerIp)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddIdentity<TestUser, IdentityRole<Guid>>()
            .AddLynxford<TestUser>(o => o.SignInRequestsPerIp = requestsPerIp);
        var app = builder.Build();
        // The test server has no client IP; a header stands in for it.
        app.Use((http, next) =>
        {
            http.Connection.RemoteIpAddress = IPAddress.Parse(http.Request.Headers["X-Test-Ip"].ToString());
            return next(http);
        });
        app.UseRateLimiter();
        app.MapPost("/sign-in", () => "ok").RequireRateLimiting(LynxfordRateLimits.SignIn);
        return app;
    }

    private static async Task<HttpStatusCode> SignInFromAsync(HttpClient client, string ip)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/sign-in", UriKind.Relative));
        request.Headers.Add("X-Test-Ip", ip);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }
}
