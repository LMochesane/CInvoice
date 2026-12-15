using System.ComponentModel.DataAnnotations;

namespace CInvoice.Shared.DTOs;

/// <summary>Client details returned by the API.</summary>
public sealed record ClientDto(
    int Id,
    string Name,
    string? CompanyName,
    string Email,
    string? PhoneNumber,
    string Address,
    string? VatNumber);

/// <summary>Client fields accepted when creating or updating a client.</summary>
public sealed record UpsertClientRequest
{
    /// <summary>The client's contact name.</summary>
    [Required(ErrorMessage = "Client name is required.")]
    [MaxLength(120)]
    public required string Name { get; init; }

    /// <summary>The company name, when applicable.</summary>
    [MaxLength(120)]
    public string? CompanyName { get; init; }

    /// <summary>The client's email address.</summary>
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Invalid email address.")]
    [MaxLength(120)]
    public required string Email { get; init; }

    /// <summary>The client's phone number, when available.</summary>
    [MaxLength(20)]
    public string? PhoneNumber { get; init; }

    /// <summary>The client's mailing address.</summary>
    [Required(ErrorMessage = "Address is required.")]
    [MaxLength(250)]
    public required string Address { get; init; }

    /// <summary>The client's VAT number, when applicable.</summary>
    [MaxLength(50)]
    public string? VatNumber { get; init; }
}
