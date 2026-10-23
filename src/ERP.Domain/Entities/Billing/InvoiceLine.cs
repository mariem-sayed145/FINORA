using ERP.Domain.Common;
using ERP.Domain.Entities.Services;

namespace ERP.Domain.Entities.Billing;

public class InvoiceLine : Entity
{
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;

    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal LineTotal { get; set; }

    public Guid? ContractServiceId { get; set; }
    public ContractService? ContractService { get; set; }

    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
}