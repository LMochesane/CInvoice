using CInvoice.Api.Services;
using CInvoice.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CInvoice.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public sealed class ClientsController(IClientService clientService) : ControllerBase
{
    /// <summary>Returns all clients ordered by name.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ClientDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClientDto>>> GetClients(
        CancellationToken cancellationToken)
    {
        var clients = await clientService.GetAllAsync(cancellationToken);
        return Ok(clients);
    }

    /// <summary>Returns a client by its identifier.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ClientDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClientDto>> GetClient(
        int id,
        CancellationToken cancellationToken)
    {
        var client = await clientService.GetByIdAsync(id, cancellationToken);
        return client is null ? NotFound() : Ok(client);
    }

    /// <summary>Creates a client.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ClientDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ClientDto>> CreateClient(
        [FromBody] UpsertClientRequest request,
        CancellationToken cancellationToken)
    {
        var client = await clientService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetClient), new { id = client.Id }, client);
    }

    /// <summary>Updates an existing client.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ClientDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClientDto>> UpdateClient(
        int id,
        [FromBody] UpsertClientRequest request,
        CancellationToken cancellationToken)
    {
        var client = await clientService.UpdateAsync(id, request, cancellationToken);
        return client is null ? NotFound() : Ok(client);
    }

    /// <summary>Deletes a client that has no invoices.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteClient(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await clientService.DeleteAsync(id, cancellationToken);
        return result switch
        {
            ClientDeleteResult.Deleted => NoContent(),
            ClientDeleteResult.NotFound => NotFound(),
            ClientDeleteResult.HasInvoices => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Client cannot be deleted",
                Detail = "This client has invoices. Remove or reassign the invoices before deleting the client."
            }),
            _ => throw new InvalidOperationException($"Unexpected client deletion result: {result}.")
        };
    }
}
