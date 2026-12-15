using CInvoice.Api.Services;
using CInvoice.Shared.DTOs;
using CInvoice.Shared.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CInvoice.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public sealed class InvoicesController(IInvoiceService invoiceService) : ControllerBase
{
    /// <summary>Returns all invoices with their clients and line items.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InvoiceDto>>> GetInvoices(
        CancellationToken cancellationToken)
    {
        var invoices = await invoiceService.GetAllAsync(cancellationToken);
        return Ok(invoices);
    }

    /// <summary>Returns an invoice by its identifier.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvoiceDto>> GetInvoice(
        int id,
        CancellationToken cancellationToken)
    {
        var invoice = await invoiceService.GetByIdAsync(id, cancellationToken);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    /// <summary>Creates an invoice with its line items.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InvoiceDto>> CreateInvoice(
        [FromBody] UpsertInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await invoiceService.CreateAsync(request, cancellationToken);
        if (result.Status == InvoiceSaveStatus.ClientNotFound)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid client",
                Detail = "Select an existing client for this invoice."
            });
        }

        if (result.Invoice is not { } invoice)
        {
            throw new InvalidOperationException("Invoice service did not return the created invoice.");
        }

        return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, invoice);
    }

    /// <summary>Updates invoice details and replaces its line items.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvoiceDto>> UpdateInvoice(
        int id,
        [FromBody] UpsertInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await invoiceService.UpdateAsync(id, request, cancellationToken);
        if (result.Status == InvoiceSaveStatus.InvoiceNotFound)
        {
            return NotFound();
        }

        if (result.Status == InvoiceSaveStatus.ClientNotFound)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid client",
                Detail = "Select an existing client for this invoice."
            });
        }

        if (result.Invoice is not { } invoice)
        {
            throw new InvalidOperationException("Invoice service did not return the updated invoice.");
        }

        return Ok(invoice);
    }

    /// <summary>Updates an invoice status.</summary>
    [HttpPut("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateInvoiceStatus(
        int id,
        [FromBody] InvoiceStatus status,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(status))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid invoice status"
            });
        }

        var updated = await invoiceService.UpdateStatusAsync(id, status, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    /// <summary>Deletes an invoice and its line items.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteInvoice(
        int id,
        CancellationToken cancellationToken)
    {
        var deleted = await invoiceService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
