using CInvoice.Api.Data;
using CInvoice.Api.Models;
using CInvoice.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CInvoice.Api.Services;

public sealed class ClientService(AppDbContext context) : IClientService
{
    public async Task<IReadOnlyList<ClientDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var clients = await context.Clients
            .AsNoTracking()
            .OrderBy(client => client.Name)
            .ToListAsync(cancellationToken);

        return clients.Select(ToDto).ToArray();
    }

    public async Task<ClientDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var client = await context.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(client => client.Id == id, cancellationToken);

        return client is null ? null : ToDto(client);
    }

    public async Task<ClientDto> CreateAsync(
        UpsertClientRequest request,
        CancellationToken cancellationToken)
    {
        var client = new Client();
        ApplyRequest(client, request);

        context.Clients.Add(client);
        await context.SaveChangesAsync(cancellationToken);

        return ToDto(client);
    }

    public async Task<ClientDto?> UpdateAsync(
        int id,
        UpsertClientRequest request,
        CancellationToken cancellationToken)
    {
        var client = await context.Clients.FindAsync([id], cancellationToken);
        if (client is null)
        {
            return null;
        }

        ApplyRequest(client, request);
        await context.SaveChangesAsync(cancellationToken);

        return ToDto(client);
    }

    public async Task<ClientDeleteResult> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var client = await context.Clients.FindAsync([id], cancellationToken);
        if (client is null)
        {
            return ClientDeleteResult.NotFound;
        }

        var hasInvoices = await context.Invoices
            .AnyAsync(invoice => invoice.ClientId == id, cancellationToken);
        if (hasInvoices)
        {
            return ClientDeleteResult.HasInvoices;
        }

        context.Clients.Remove(client);
        await context.SaveChangesAsync(cancellationToken);

        return ClientDeleteResult.Deleted;
    }

    private static void ApplyRequest(Client client, UpsertClientRequest request)
    {
        client.Name = request.Name.Trim();
        client.CompanyName = NormalizeOptional(request.CompanyName);
        client.Email = request.Email.Trim();
        client.PhoneNumber = NormalizeOptional(request.PhoneNumber);
        client.Address = request.Address.Trim();
        client.VatNumber = NormalizeOptional(request.VatNumber);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ClientDto ToDto(Client client) =>
        new(
            client.Id,
            client.Name,
            client.CompanyName,
            client.Email,
            client.PhoneNumber,
            client.Address,
            client.VatNumber);
}
