using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using Sufficit.Finance;

namespace Sufficit.Client.Controllers.Finance;

/// <summary>Identifies a blocked payer independently of the wording of a 409 response.</summary>
/// <remarks>Only the authorized context hint is carried forward. Never display an arbitrary HTTP body.</remarks>
public sealed class BankSlipDirectBillingException : HttpRequestException
{
    public Guid? FinancialResponsibleContextId { get; }

    private BankSlipDirectBillingException(string message, Guid? responsible)
#if NET5_0_OR_GREATER
        : base(message, null, HttpStatusCode.Conflict)
#else
        : base(message)
#endif
        => FinancialResponsibleContextId = responsible;

    internal static BankSlipDirectBillingException? FromConflict(string content)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("code", out var code)
                || code.ValueKind != JsonValueKind.String
                || code.GetString() != DirectBillingDisabledException.ErrorCode)
                return null;

            Guid? responsible = root.TryGetProperty("financialResponsibleContextId", out var id)
                && id.ValueKind == JsonValueKind.String && id.TryGetGuid(out var value) && value != Guid.Empty
                    ? value : null;
            var policyOnly = root.TryGetProperty("reason", out var reason)
                && reason.ValueKind == JsonValueKind.String && reason.GetString() == "billing_policy";
            // Older endpoints returned only the code and a localized message.
            return new BankSlipDirectBillingException(policyOnly
                ? DirectBillingDisabledException.PolicyMessage : DirectBillingDisabledException.RepresentedMessage, responsible);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
