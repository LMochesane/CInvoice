using CInvoice.Shared.DTOs;

namespace CInvoice.Api.Services;

public interface IClientService
{
    Task<IReadOnlyList<ClientDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<ClientDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<ClientDto> CreateAsync(UpsertClientRequest request, CancellationToken cancellationToken);
    Task<ClientDto?> UpdateAsync(int id, UpsertClientRequest request, CancellationToken cancellationToken);
    Task<ClientDeleteResult> DeleteAsync(int id, CancellationToken cancellationToken);
}

public enum ClientDeleteResult
{
    NotFound,
    HasInvoices,
    Deleted
}
