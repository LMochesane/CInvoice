using System.ComponentModel.DataAnnotations;
using CInvoice.Shared.Enums;

namespace CInvoice.Shared.DTOs;

/// <summary>Invoice details returned by the API.</summary>
public sealed record InvoiceDto(
    int Id,
    string InvoiceNumber,
    DateTimeOffset IssueDate,
    DateTimeOffset DueDate,
    InvoiceStatus Status,
    string? Notes,
    int ClientId,
    string ClientName,
    decimal DiscountPercentage,
    decimal TaxRate,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    IReadOnlyList<InvoiceItemDto> Items);

/// <summary>Invoice line details and calculated amounts returned by the API.</summary>
public sealed record InvoiceItemDto(
    int Id,
    string Description,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxableAmount);

/// <summary>Invoice fields accepted when creating or updating an invoice.</summary>
public sealed record UpsertInvoiceRequest : IValidatableObject
{
    /// <summary>The invoice's unique identifying number.</summary>
    [Required(ErrorMessage = "Invoice number is required.")]
    [MaxLength(50)]
    public required string InvoiceNumber { get; init; }

    /// <summary>The date the invoice was issued.</summary>
    public required DateTimeOffset IssueDate { get; init; }

    /// <summary>The date payment is due.</summary>
    public required DateTimeOffset DueDate { get; init; }

    /// <summary>The current invoice status.</summary>
    [EnumDataType(typeof(InvoiceStatus))]
    public InvoiceStatus Status { get; init; } = InvoiceStatus.Draft;

    /// <summary>Optional notes displayed with the invoice.</summary>
    [MaxLength(2000)]
    public string? Notes { get; init; }

    /// <summary>The client receiving the invoice.</summary>
    [Range(1, int.MaxValue)]
    public int ClientId { get; init; }

    /// <summary>Invoice-wide discount percentage applied before standard tax.</summary>
    [Range(typeof(decimal), "0", "100")]
    public decimal DiscountPercentage { get; init; }

    /// <summary>The invoice's line items.</summary>
    [Required]
    [MinLength(1, ErrorMessage = "Add at least one line item.")]
    public required List<UpsertInvoiceItemRequest> Items { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var validationResults = new List<ValidationResult>();
        if (string.IsNullOrWhiteSpace(InvoiceNumber))
        {
            validationResults.Add(new ValidationResult(
                "Invoice number is required.",
                [nameof(InvoiceNumber)]));
        }

        if (DueDate.Date < IssueDate.Date)
        {
            validationResults.Add(new ValidationResult(
                "Due date must be on or after the issue date.",
                [nameof(DueDate)]));
        }

        if (Items is null)
        {
            validationResults.Add(new ValidationResult(
                "Add at least one line item.",
                [nameof(Items)]));
            return validationResults;
        }

        for (var index = 0; index < Items.Count; index++)
        {
            var item = Items[index];
            if (item is null)
            {
                validationResults.Add(new ValidationResult(
                    $"Line item {index + 1} is required.",
                    [nameof(Items)]));
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Description))
            {
                validationResults.Add(new ValidationResult(
                    $"Line {index + 1}: Description is required.",
                    [nameof(Items)]));
            }

            var itemResults = new List<ValidationResult>();
            Validator.TryValidateObject(item, new ValidationContext(item), itemResults, validateAllProperties: true);
            validationResults.AddRange(itemResults.Select(result => new ValidationResult(
                $"Line {index + 1}: {result.ErrorMessage}",
                [nameof(Items)])));
        }

        return validationResults;
    }
}

/// <summary>Line item fields accepted with an invoice.</summary>
public sealed record UpsertInvoiceItemRequest
{
    /// <summary>The product or service description.</summary>
    [Required(ErrorMessage = "Line item description is required.")]
    [MaxLength(250)]
    public required string Description { get; init; }

    /// <summary>The number of units invoiced.</summary>
    [Range(1, 1000000)]
    public int Quantity { get; init; }

    /// <summary>The unit price before tax and discount.</summary>
    [Range(typeof(decimal), "0", "999999999999")]
    public decimal UnitPrice { get; init; }
}
