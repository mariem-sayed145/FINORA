using ERP.Domain.Common;
using ERP.Domain.Entities.CRM;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Entities.Services;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.Billing;

public class Invoice : AuditableEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }

    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public string? CurrencyCode { get; set; }
    public string? Notes { get; set; }

    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;

    public Guid? ContractId { get; set; }
    public Contract? Contract { get; set; }

    /// <summary>
    /// Optional link to the contracted service this invoice bills for
    /// (SRS-INV-001 traceability, API E117 header).
    /// </summary>
    public Guid? ContractedServiceId { get; set; }
    public ContractService? ContractedService { get; set; }

    /// <summary>
    /// Optional link to the assignment whose delivered work is being billed
    /// (SRS-INV-001 traceability, API E117 header).
    /// </summary>
    public Guid? AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }

    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    /// <summary>
    /// Credits issued against this invoice. Each one reduces what the client owes
    /// without altering the issued invoice itself (SRS-FR-041).
    /// </summary>
    public ICollection<CreditNote> CreditNotes { get; set; } = new List<CreditNote>();
}