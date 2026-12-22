using Microsoft.Extensions.Logging.Abstractions;
using Sufficit.Client.Controllers;
using Sufficit.Client.Controllers.Telephony;
using Sufficit.Client.IntegrationTests;
using Sufficit.Net.Http;
using Sufficit.Resources.Fail2Ban;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Sufficit.Client.Tests.Telephony;

public sealed class Fail2BanRequestTests
{
    private const string Ip = "2001:db8::1";
    private const string Jail = "asterisk-security";
    private static readonly Fail2BanSipStatus Unknown = new("a", Ip, DateTimeOffset.UtcNow, false, null, null, null);

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task CheckPreservesUnknownAndEscapesIPv6(HttpStatusCode code)
    {
        var client = Client(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("/telephony/fail2ban/status?ip=2001%3Adb8%3A%3A1", request.RequestUri!.PathAndQuery);
            var rows = new List<Fail2BanSipStatus> { Unknown };
            if (code == HttpStatusCode.OK)
                rows.Add(new("b", Ip, DateTimeOffset.UtcNow, true, true, [Jail], null));
            return Task.FromResult(new HttpResponseMessage(code) { Content = JsonContent.Create(rows) });
        });
        var result = await client.Status(Ip);
        Assert.False(result[0].Read);
        Assert.Null(result[0].Blocked);
        if (code == HttpStatusCode.OK) Assert.True(result[1].Blocked);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, true)]
    [InlineData(HttpStatusCode.OK, false)]
    [InlineData(HttpStatusCode.ServiceUnavailable, null)]
    public async Task ReleaseIsSentOnceAndReturnsTheExactReceipt(HttpStatusCode code, bool? released)
    {
        var count = 0;
        var command = new Fail2BanSipUnbanRequest(Ip, "a", Jail, "Chamado 42");
        var client = Client(async request =>
        {
            count++;
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/telephony/fail2ban/unban", request.RequestUri!.AbsolutePath);
            Assert.Equal(command, await request.Content!.ReadFromJsonAsync<Fail2BanSipUnbanRequest>());
            var receipt = released.HasValue ? Unknown with { Read = true, Blocked = false, Released = released, Jails = [] } : Unknown;
            return new(code) { Content = JsonContent.Create(receipt) };
        });
        Assert.Equal(released, (await client.Unban(command)).Released);
        Assert.Equal(1, count);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task RejectionIsNotAClearStatus(HttpStatusCode code)
    {
        var client = Client(_ => Task.FromResult(new HttpResponseMessage(code)));
        Assert.Equal(code, (await Assert.ThrowsAsync<HttpRequestException>(() => client.Status(Ip))).StatusCode);
        Assert.Equal(code, (await Assert.ThrowsAsync<HttpRequestException>(() => client.Unban(new(Ip, "a", Jail, "ticket")))).StatusCode);
    }

    [Fact]
    public async Task AReceiptForADifferentIpIsNeverUsed()
    {
        var client = Client(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = JsonContent.Create(Unknown with { Ip = "192.0.2.14", Read = true, Released = true }) }));
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => client.Unban(new(Ip, "a", Jail, "ticket")));
    }

    [Fact]
    public async Task ExceptionListCreationAndRemovalUseTheirOwnRoutes()
    {
        var entry = new Fail2BanIgnoreEntry(Guid.NewGuid(), Ip, null, "Operadora", null, DateTime.UtcNow);
        var client = Client(async request =>
        {
            if (request.Method == HttpMethod.Delete)
            {
                Assert.Equal($"/telephony/fail2ban/ignore/{entry.Id:D}", request.RequestUri!.AbsolutePath);
                return new(HttpStatusCode.NoContent);
            }
            Assert.Equal("/telephony/fail2ban/ignore", request.RequestUri!.AbsolutePath);
            if (request.Method == HttpMethod.Get)
                return new(HttpStatusCode.OK) { Content = JsonContent.Create(new[] { entry }) };
            Assert.Equal(HttpMethod.Post, request.Method);
            var body = await request.Content!.ReadFromJsonAsync<Fail2BanIgnoreRequest>();
            Assert.Equal(entry.Address, body!.Address);
            Assert.Equal(entry.Reason, body.Reason);
            Assert.Null(body.Server);
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(entry) };
        });
        Assert.Equal(entry, Assert.Single(await client.ListIgnore()));
        Assert.Equal(entry, await client.AddIgnore(new() { Address = Ip, Reason = entry.Reason }));
        Assert.True(await client.RemoveIgnore(entry.Id));
        var stale = Client(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        Assert.False(await stale.RemoveIgnore(entry.Id));
    }

    [Fact]
    public async Task AdministrativeOverviewPreservesPartialResultsAndFilters()
    {
        var cb = new AuthenticatedControllerBase(new StaticTokenProvider("fixture"),
            new HttpClient(new Handler(async request =>
            {
                Assert.Equal(HttpMethod.Post, request.Method);
                Assert.Equal("/resources/fail2ban/overview", request.RequestUri!.PathAndQuery);
                var search = await request.Content!.ReadFromJsonAsync<Fail2BanBlockedAddressSearchParameters>();
                Assert.Equal(Ip, search!.IP);
                return new(HttpStatusCode.OK) { Content = JsonContent.Create(new Fail2BanOverview
                {
                    ReadServers = ["a"], UnavailableServers = ["b"], SipOnlyServers = ["a"],
                    Items = [new() { Jail = Jail, Server = "a", IP = Ip }]
                }) };
            })) { BaseAddress = new Uri("https://fixture.invalid/") },
            new JsonSerializerOptions(JsonSerializerDefaults.Web), NullLogger.Instance);
        var overview = await new ResourcesControllerSection(cb).Fail2Ban.Overview(new() { IP = Ip });
        Assert.Equal(Ip, Assert.Single(overview.Items).IP);
        Assert.Equal("a", Assert.Single(overview.ReadServers));
        Assert.Equal("a", Assert.Single(overview.SipOnlyServers));
        Assert.Equal("b", Assert.Single(overview.UnavailableServers));
    }

    private static TelephonyFail2BanControllerSection Client(Func<HttpRequestMessage, Task<HttpResponseMessage>> handle)
        => new TelephonyControllerSection(new AuthenticatedControllerBase(new StaticTokenProvider("fixture"),
            new HttpClient(new Handler(handle)) { BaseAddress = new Uri("https://fixture.invalid/") },
            new JsonSerializerOptions(JsonSerializerDefaults.Web), NullLogger.Instance)).Fail2Ban;

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handle) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("Bearer fixture", request.Headers.Authorization?.ToString());
            return handle(request);
        }
    }
}
