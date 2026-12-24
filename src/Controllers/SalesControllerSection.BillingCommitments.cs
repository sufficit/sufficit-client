using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
namespace Sufficit.Client.Controllers;
public sealed class BillingCommitmentServiceDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public decimal MonthlyAmount { get; set; }
}
/// <summary>One month issued and not debited because the customer had no balance.</summary>
public sealed class BillingPendingMonthDto
{
    public Guid ServiceId { get; set; }
    public string Title { get; set; } = "";
    public DateTime Competence { get; set; }
    public decimal Amount { get; set; }
}
public sealed class BillingCommitmentCustomerDto
{
    public Guid ContextId { get; set; }
    public string Title { get; set; } = "";
    public Guid PayerId { get; set; }
    public string PayerTitle { get; set; } = "";
    public DateTime? DueDate { get; set; }
    public decimal Commitment { get; set; }
    public decimal Balance { get; set; }
    /// <summary>Already debited and not covered (negative balance).</summary>
    public decimal Debt { get; set; }
    /// <summary>Months issued and not debited yet for lack of balance.</summary>
    public decimal Pending { get; set; }
    /// <summary>What must be paid today: debited debt plus pending months, less any available balance.</summary>
    public decimal Due { get; set; }
    public decimal Amount { get; set; }
    public List<BillingCommitmentServiceDto> Services { get; set; } = new();
    public List<BillingPendingMonthDto> PendingMonths { get; set; } = new();
}
public sealed class BillingCommitmentPayerDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public int Customers { get; set; }
    public bool Representative { get; set; }
    public decimal Commitment { get; set; }
    public decimal Balance { get; set; }
    /// <summary>Already debited and not covered (negative balance).</summary>
    public decimal Debt { get; set; }
    /// <summary>Months issued and not debited yet for lack of balance.</summary>
    public decimal Pending { get; set; }
    /// <summary>What must be paid today: debited debt plus pending months, less any available balance.</summary>
    public decimal Due { get; set; }
    public decimal Amount { get; set; }
}
public sealed class BillingCommitmentsDto
{
    public List<BillingCommitmentCustomerDto> Items { get; set; } = new();
    public List<BillingCommitmentPayerDto> Payers { get; set; } = new();
    public int TotalCustomers { get; set; }
    public int? NextOffset { get; set; }
    public decimal Commitment { get; set; }
    /// <summary>Already debited and not covered (negative balance).</summary>
    public decimal Debt { get; set; }
    /// <summary>Months issued and not debited yet for lack of balance.</summary>
    public decimal Pending { get; set; }
    /// <summary>What must be paid today: debited debt plus pending months, less any available balance.</summary>
    public decimal Due { get; set; }
    public decimal Amount { get; set; }
    public DateTime AsOfUtc { get; set; }
}
public sealed partial class SalesControllerSection
{
    [Authorize(Roles = ManagementRoles)]
    public Task<BillingCommitmentsDto?> GetBillingCommitments(string from, string to, Guid? contextId, int offset, CancellationToken ct)
        => Request<BillingCommitmentsDto>(new HttpRequestMessage(HttpMethod.Get, new Uri(
            $"{Controller}/billingcheckout/commitments?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}&offset={offset}"
            + (contextId.HasValue ? $"&contextId={contextId:D}" : ""), UriKind.Relative)), ct);
}
