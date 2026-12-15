using CInvoice.Api.Data;
using CInvoice.Api.Models;
using CInvoice.Shared.DTOs;
using CInvoice.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace CInvoice.Api.Services;

public sealed class InvoiceService(AppDbContext context) : IInvoiceService
{
    public async Task<IReadOnlyList<InvoiceDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var invoices = await context.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Client)
            .Include(invoice => invoice.Items)
            .OrderByDescending(invoice => invoice.IssueDate)
            .ThenBy(invoice => invoice.InvoiceNumber)
            .ToListAsync(cancellationToken);

        return invoices.Select(ToDto).ToArray();
    }

    public async Task<InvoiceDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var invoice = await context.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Client)
            .Include(invoice => invoice.Items)
            .FirstOrDefaultAsync(invoice => invoice.Id == id, cancellationToken);

        return invoice is null ? null : ToDto(invoice);
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken cancellationToken)
    {
        var invoices = await context.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Items)
            .ToListAsync(cancellationToken);

        var amountsByInvoice = invoices.ToDictionary(
            invoice => invoice.Id,
            invoice => InvoiceCalculator.Calculate(
                invoice.Items.Select(item => new UpsertInvoiceItemRequest
                {
                    Description = item.Description,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                }),
                invoice.DiscountPercentage,
                invoice.TaxRate).TotalAmount);

        var recentInvoices = await context.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Client)
            .Include(invoice => invoice.Items)
            .OrderByDescending(invoice => invoice.IssueDate)
            .ThenByDescending(invoice => invoice.Id)
            .Take(5)
            .ToListAsync(cancellationToken);

        var clientCount = await context.Clients.CountAsync(cancellationToken);
        var totalInvoiced = invoices
            .Where(invoice => invoice.Status is InvoiceStatus.Sent or InvoiceStatus.Paid or InvoiceStatus.Overdue)
            .Sum(invoice => amountsByInvoice[invoice.Id]);

        return new DashboardSummaryDto(
            totalInvoiced,
            invoices.Where(invoice => invoice.Status == InvoiceStatus.Paid)
                .Sum(invoice => amountsByInvoice[invoice.Id]),
            invoices.Where(invoice => invoice.Status == InvoiceStatus.Sent)
                .Sum(invoice => amountsByInvoice[invoice.Id]),
            invoices.Where(invoice => invoice.Status == InvoiceStatus.Overdue)
                .Sum(invoice => amountsByInvoice[invoice.Id]),
            clientCount,
            recentInvoices.Select(ToDto).ToArray());
    }

    public async Task<InvoiceSaveResult> CreateAsync(
        UpsertInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var client = await context.Clients
            .FirstOrDefaultAsync(client => client.Id == request.ClientId, cancellationToken);
        if (client is null)
        {
            return new InvoiceSaveResult(InvoiceSaveStatus.ClientNotFound, null);
        }

        var invoice = new Invoice
        {
            Client = client
        };
        ApplyRequest(invoice, request);

        context.Invoices.Add(invoice);
        await context.SaveChangesAsync(cancellationToken);

        return new InvoiceSaveResult(InvoiceSaveStatus.Saved, ToDto(invoice));
    }

    public async Task<InvoiceSaveResult> UpdateAsync(
        int id,
        UpsertInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var invoice = await context.Invoices
            .Include(existing => existing.Client)
            .Include(existing => existing.Items)
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);
        if (invoice is null)
        {
            return new InvoiceSaveResult(InvoiceSaveStatus.InvoiceNotFound, null);
        }

        var client = await context.Clients
            .FirstOrDefaultAsync(client => client.Id == request.ClientId, cancellationToken);
        if (client is null)
        {
            return new InvoiceSaveResult(InvoiceSaveStatus.ClientNotFound, null);
        }

        ApplyRequest(invoice, request);
        invoice.Client = client;
        context.InvoiceItems.RemoveRange(invoice.Items);
        invoice.Items.Clear();
        foreach (var requestItem in request.Items)
        {
            invoice.Items.Add(CreateItem(requestItem));
        }

        await context.SaveChangesAsync(cancellationToken);
        return new InvoiceSaveResult(InvoiceSaveStatus.Saved, ToDto(invoice));
    }

    public async Task<bool> UpdateStatusAsync(
        int id,
        InvoiceStatus status,
        CancellationToken cancellationToken)
    {
        var invoice = await context.Invoices.FindAsync([id], cancellationToken);
        if (invoice is null)
        {
            return false;
        }

        invoice.Status = status;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var invoice = await context.Invoices.FindAsync([id], cancellationToken);
        if (invoice is null)
        {
            return false;
        }

        context.Invoices.Remove(invoice);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static void ApplyRequest(Invoice invoice, UpsertInvoiceRequest request)
    {
        invoice.InvoiceNumber = request.InvoiceNumber.Trim();
        invoice.IssueDate = request.IssueDate.UtcDateTime;
        invoice.DueDate = request.DueDate.UtcDateTime;
        invoice.Status = request.Status;
        invoice.Notes = NormalizeOptional(request.Notes);
        invoice.ClientId = request.ClientId;
        invoice.DiscountPercentage = request.DiscountPercentage;
        invoice.TaxRate = InvoiceCalculator.StandardTaxRate;
    }

    private static InvoiceItem CreateItem(UpsertInvoiceItemRequest request) =>
        new()
        {
            Description = request.Description.Trim(),
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice
        };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static InvoiceDto ToDto(Invoice invoice)
    {
        var requestItems = invoice.Items.Select(item => new UpsertInvoiceItemRequest
        {
            Description = item.Description,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice
        }).ToArray();
        var amounts = InvoiceCalculator.Calculate(
            requestItems,
            invoice.DiscountPercentage,
            invoice.TaxRate);
        var items = invoice.Items
            .Zip(amounts.Lines, (item, lineAmounts) => new InvoiceItemDto(
                item.Id,
                item.Description,
                item.Quantity,
                item.UnitPrice,
                lineAmounts.Subtotal,
                lineAmounts.DiscountAmount,
                lineAmounts.TaxableAmount))
            .ToArray();

        return new InvoiceDto(
            invoice.Id,
            invoice.InvoiceNumber,
            AsUtcOffset(invoice.IssueDate),
            AsUtcOffset(invoice.DueDate),
            invoice.Status,
            invoice.Notes,
            invoice.ClientId,
            invoice.Client?.Name ?? string.Empty,
            invoice.DiscountPercentage,
            invoice.TaxRate,
            amounts.Subtotal,
            amounts.DiscountAmount,
            amounts.TaxAmount,
            amounts.TotalAmount,
            items);
    }

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
