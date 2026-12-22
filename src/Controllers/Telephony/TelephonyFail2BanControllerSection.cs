using Sufficit.Net.Http;
using Sufficit.Resources.Fail2Ban;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Sufficit.Client.Controllers.Telephony
{
    /// <summary>Authenticated access to SIP blocks and persistent exceptions on voice nodes.</summary>
    /// <remarks>
    /// Use APIClientService.Telephony.Fail2Ban for a single address. Administrative searches
    /// and bulk operations remain in Resources.Fail2Ban. A 503 may carry an unread receipt.
    /// Check Read before interpreting Blocked or Released. Never retry a release automatically.
    /// </remarks>
    public sealed class TelephonyFail2BanControllerSection : AuthenticatedControllerSection
    {
        private const string Prefix = TelephonyControllerSection.Controller + "/fail2ban";
        private readonly JsonSerializerOptions _json;

        /// <summary>Uses the parent client's authentication and JSON settings.</summary>
        public TelephonyFail2BanControllerSection(IAuthenticatedControllerBase controller) : base(controller)
            => _json = controller.Json;

        /// <summary>Checks one IPv4 or IPv6 address. Unread or absent nodes have unknown state.</summary>
        public async Task<Fail2BanSipStatus[]> Status(string ip, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ip)) throw new ArgumentException("An IP address is required.", nameof(ip));
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{Prefix}/status?ip={Uri.EscapeDataString(ip.Trim())}");
            using var response = await SendAsync(request, cancellationToken);
            var nodes = await Read<Fail2BanSipStatus[]>(response, cancellationToken, allowUnavailable: true);
            if (nodes.Any(node => !Matches(node, ip.Trim(), response)))
                throw new System.Text.Json.JsonException("Unexpected Fail2Ban status.");
            return nodes;
        }

        /// <summary>Requests one release on the selected node and jail, preserving the server's verification result.</summary>
        public async Task<Fail2BanSipStatus> Unban(Fail2BanSipUnbanRequest release, CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{Prefix}/unban")
                { Content = JsonContent.Create(release, options: _json) };
            using var response = await SendAsync(request, cancellationToken);
            var result = await Read<Fail2BanSipStatus>(response, cancellationToken, allowUnavailable: true);
            if (result.Node != release.Node || !Matches(result, release.Ip, response))
                throw new System.Text.Json.JsonException("Unexpected Fail2Ban release receipt.");
            return result;
        }

        /// <summary>Lists active, persistent exceptions, including those shared by all voice nodes.</summary>
        public async Task<Fail2BanIgnoreEntry[]> ListIgnore(CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{Prefix}/ignore");
            using var response = await SendAsync(request, cancellationToken);
            return await Read<Fail2BanIgnoreEntry[]>(response, cancellationToken);
        }

        /// <summary>Returns the new or already active exception for this address and optional server.</summary>
        public async Task<Fail2BanIgnoreEntry> AddIgnore(Fail2BanIgnoreRequest entry, CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{Prefix}/ignore")
                { Content = JsonContent.Create(entry, options: _json) };
            using var response = await SendAsync(request, cancellationToken);
            return await Read<Fail2BanIgnoreEntry>(response, cancellationToken);
        }

        /// <summary>Removes one persistent exception. Returns false when its ID was not found.</summary>
        public async Task<bool> RemoveIgnore(Guid id, CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, $"{Prefix}/ignore/{id:D}");
            using var response = await SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return false;
            await response.EnsureSuccess(cancellationToken);
            return true;
        }

        private static bool Matches(Fail2BanSipStatus? row, string ip, HttpResponseMessage response)
            => row != null && !string.IsNullOrWhiteSpace(row.Node)
                && IPAddress.TryParse(ip, out var requested) && IPAddress.TryParse(row.Ip, out var actual)
                && requested.Equals(actual) && (!row.Read || response.IsSuccessStatusCode);

        private async Task<T> Read<T>(HttpResponseMessage response, CancellationToken token, bool allowUnavailable = false)
            where T : class
        {
            if (!allowUnavailable || response.StatusCode != HttpStatusCode.ServiceUnavailable)
                await response.EnsureSuccess(token);
            return await response.Content.ReadFromJsonAsync<T>(_json, token)
                ?? throw new System.Text.Json.JsonException("Missing Fail2Ban response.");
        }
    }
}
