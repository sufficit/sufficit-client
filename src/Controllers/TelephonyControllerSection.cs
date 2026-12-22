using Microsoft.Extensions.Logging;
using Sufficit.Client.Controllers.Telephony;
using Sufficit.Contacts;
using Sufficit.Net.Http;
using Sufficit.Telephony;
using Sufficit.Telephony.Dashboard;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Sufficit.Client.Controllers
{
    public sealed class TelephonyControllerSection : AuthenticatedControllerSection
    {
        public const string Controller = "/telephony";

        private readonly ILogger _logger;
        private readonly JsonSerializerOptions _json;

        public TelephonyControllerSection(IAuthenticatedControllerBase cb) : base(cb)
        {
            Asterisk = new TelephonyAsteriskControllerSection(cb);
            Audio = new TelephonyAudioControllerSection(cb);
            Billing = new TelephonyBillingControllerSection(cb);
            Call = new TelephonyCallControllerSection(cb);
            CallDispatch = new TelephonyCallDispatchControllerSection(cb);
            Carrier = new TelephonyCarrierControllerSection(cb);
            CallGroup = new TelephonyCallGroupControllerSection(cb);
            Destination = new TelephonyDestinationControllerSection(cb);
            DID = new TelephonyDIDControllerSection(cb);
            ChromeExtension = new TelephonyChromeExtensionControllerSection(cb);
            EndPoint = new TelephonyEndPointControllerSection(cb);
            EventsPanel = new TelephonyEventsPanelControllerSection(cb);
            Fail2Ban = new TelephonyFail2BanControllerSection(cb);
            Interconnection = new TelephonyInterconnectionControllerSection(cb);
            IVR = new TelephonyIVRControllerSection(cb); 
            CallForward = new TelephonyCallForwardControllerSection(cb);
            MusicOnHold = new TelephonyMusicOnHoldControllerSection(cb);
            Monitor = new TelephonyMonitorControllerSection(cb);
            Outbound = new TelephonyOutboundControllerSection(cb);
            Portability = new TelephonyPortabilityControllerSection(cb);
            DIDTest = new TelephonyDIDTestControllerSection(cb);
            Queue = new TelephonyQueueControllerSection(cb);
            Routes = new TelephonyRoutesControllerSection(cb);
            VoiceMail = new TelephonyVoiceMailControllerSection(cb);
            WebRTC = new TelephonyWebRTCControllerSection(cb);

            _logger = cb.Logger;
            _json = cb.Json;
        }
    
        public Task<Guid?> WebRTCKey()
        {
            string requestEndpoint = $"{Controller}/webrtckey";
            var uri = new Uri(requestEndpoint, UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Get, uri);
            return RequestStruct<Guid>(message, CancellationToken.None); 
        }

        public Task<TelephonyHomeSummary> HomeSummary(CancellationToken cancellationToken = default)
        {
            var uri = new Uri($"{Controller}/dashboard/summary", UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Get, uri);
            return Request<TelephonyHomeSummary>(message, cancellationToken)!;
        }

        public async Task<Organization?> GetOrganization(Guid contextId, CancellationToken cancellationToken = default)
        {
            var query = System.Web.HttpUtility.ParseQueryString(string.Empty);
            query["contextid"] = contextId.ToString();

            var uri = new Uri($"{Controller}/organization?{query}", UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Get, uri);

            var json = await RequestString(message, cancellationToken);
            return !string.IsNullOrWhiteSpace(json)
                ? Sufficit.Json.JsonSerializer.Deserialize<Organization>(json)
                : null;
        }

        public Task<IEnumerable<PurgeReportItem>> PurgeOrganization(Guid contextId, bool testing = true, CancellationToken cancellationToken = default)
        {
            var query = System.Web.HttpUtility.ParseQueryString(string.Empty);
            query["contextid"] = contextId.ToString();
            query["testing"] = testing.ToString();

            var uri = new Uri($"{Controller}/organization?{query}", UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Delete, uri);
            return RequestMany<PurgeReportItem>(message, cancellationToken);
        }

        public TelephonyAsteriskControllerSection Asterisk { get; }
        public TelephonyAudioControllerSection Audio { get; }
        public TelephonyBillingControllerSection Billing { get; }
        public TelephonyCallControllerSection Call { get; }
        public TelephonyCallDispatchControllerSection CallDispatch { get; }
        public TelephonyCarrierControllerSection Carrier { get; }
        public TelephonyCallGroupControllerSection CallGroup { get; }
        public TelephonyChromeExtensionControllerSection ChromeExtension { get; }
        public TelephonyDestinationControllerSection Destination { get; }
        public TelephonyDIDControllerSection DID { get; }
        public TelephonyEndPointControllerSection EndPoint { get; }
        public TelephonyEventsPanelControllerSection EventsPanel { get; }
        /// <summary>Single-address SIP operations and persistent voice exceptions.</summary>
        public TelephonyFail2BanControllerSection Fail2Ban { get; }
        public TelephonyInterconnectionControllerSection Interconnection { get; }
        public TelephonyIVRControllerSection IVR { get; }
        public TelephonyCallForwardControllerSection CallForward { get; }
        public TelephonyMusicOnHoldControllerSection MusicOnHold { get; }
        public TelephonyMonitorControllerSection Monitor { get; }
        public TelephonyOutboundControllerSection Outbound { get; }
        public TelephonyPortabilityControllerSection Portability { get; }

        public TelephonyDIDTestControllerSection DIDTest { get; }
        public TelephonyQueueControllerSection Queue { get; }
        public TelephonyRoutesControllerSection Routes { get; }
        public TelephonyVoiceMailControllerSection VoiceMail { get; }
        public TelephonyWebRTCControllerSection WebRTC { get; }


        public async Task<IEnumerable<ICallRecordBasic>> CallSearchAsync(CallSearchParameters parameters, CancellationToken cancellationToken)
        {            
            string requestEndpoint = $"{Controller}/calls";
            string query = parameters.ToQueryString();
            _logger.LogTrace("CallSearchAsync: {query}", query);

            string uri = $"{requestEndpoint}?{query}";
            var message = new HttpRequestMessage(HttpMethod.Get, uri);
            return await RequestMany<CallRecord>(message, cancellationToken);
        }

        #region WEB CALL BACK

        public Task<HttpResponseMessage> WebCallBack(ExternalCallRequest request, CancellationToken cancellationToken = default)
        {
            string requestEndpoint = $"{Controller}/webcallback";
            var uri = new Uri(requestEndpoint, UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Post, uri);
            message.Content = JsonContent.Create(request, null, _json);
            return SendAsync(message, cancellationToken);
        }

        #endregion

        public async Task<IEnumerable<IIdTitlePair>> Carriers (CancellationToken cancellationToken = default)
        {
            string requestEndpoint = $"{Controller}/carrier";
            string uri = $"{requestEndpoint}";
            var message = new HttpRequestMessage(HttpMethod.Get, uri);
            return await RequestMany<Contact>(message, cancellationToken);
        }

        protected override string[]? AnonymousPaths { get; } = {
            $"{Controller}/webcallback",
            $"{Controller}/dashboard/summary",
        };
    }
}
