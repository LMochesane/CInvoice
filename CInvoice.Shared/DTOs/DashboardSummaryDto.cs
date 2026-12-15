namespace CInvoice.Shared.DTOs;

/// <summary>Summary metrics and recent invoices for the authenticated dashboard.</summary>
public sealed record DashboardSummaryDto(
    decimal TotalInvoiced,
    decimal TotalPaid,
    decimal PendingBalance,
    decimal OverdueBalance,
    int ClientCount,
    IReadOnlyList<InvoiceDto> RecentInvoices);
