using CInvoice.Shared.DTOs;
using CInvoice.Shared.Enums;

namespace CInvoice.Api.Services;

public interface IInvoiceService
{
    Task<IReadOnlyList<InvoiceDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<InvoiceDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken);
    Task<InvoiceSaveResult> CreateAsync(
        UpsertInvoiceRequest request,
        CancellationToken cancellationToken);
    Task<InvoiceSaveResult> UpdateAsync(
        int id,
        UpsertInvoiceRequest request,
        CancellationToken cancellationToken);
    Task<bool> UpdateStatusAsync(
        int id,
        InvoiceStatus status,
        CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}

public enum InvoiceSaveStatus
{
    Saved,
    InvoiceNotFound,
    ClientNotFound
}

public sealed record InvoiceSaveResult(InvoiceSaveStatus Status, InvoiceDto? Invoice);
