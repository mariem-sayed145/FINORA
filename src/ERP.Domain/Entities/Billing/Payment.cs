using ERP.Domain.Common;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.Billing;

public class Payment : AuditableEntity
{
    public string PaymentReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? CurrencyCode { get; set; }
    public DateTime PaymentDate { get; set; }
    public string Method { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? ExternalReference { get; set; }
    public string? Notes { get; set; }

    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
}