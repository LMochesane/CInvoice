namespace CInvoice.Shared.DTOs;

public sealed record InvoiceLineAmounts(
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxableAmount);

public sealed record InvoiceAmounts(
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    IReadOnlyList<InvoiceLineAmounts> Lines);

public static class InvoiceCalculator
{
    public const decimal StandardTaxRate = 15m;

    public static InvoiceAmounts Calculate(
        IEnumerable<UpsertInvoiceItemRequest> items,
        decimal discountPercentage,
        decimal invoiceTaxRate)
    {
        ArgumentNullException.ThrowIfNull(items);

        var lines = items.Select(item =>
        {
            ArgumentNullException.ThrowIfNull(item);

            var subtotal = RoundMoney(item.Quantity * item.UnitPrice);
            var discountAmount = RoundMoney(subtotal * discountPercentage / 100m);
            var taxableAmount = subtotal - discountAmount;

            return new InvoiceLineAmounts(
                subtotal,
                discountAmount,
                taxableAmount);
        }).ToArray();

        var totalSubtotal = lines.Sum(line => line.Subtotal);
        var totalDiscount = lines.Sum(line => line.DiscountAmount);
        var taxAmount = RoundMoney((totalSubtotal - totalDiscount) * invoiceTaxRate / 100m);

        return new InvoiceAmounts(
            totalSubtotal,
            totalDiscount,
            taxAmount,
            totalSubtotal - totalDiscount + taxAmount,
            lines);
    }

    private static decimal RoundMoney(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}
