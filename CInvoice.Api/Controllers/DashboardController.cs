using CInvoice.Api.Services;
using CInvoice.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CInvoice.Api.Controllers;

[Authorize]
[Route("api/dashboard")]
[ApiController]
public sealed class DashboardController(IInvoiceService invoiceService) : ControllerBase
{
    /// <summary>Returns invoice totals, client count, and recent invoices.</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(
        CancellationToken cancellationToken)
    {
        var summary = await invoiceService.GetDashboardSummaryAsync(cancellationToken);
        return Ok(summary);
    }
}
