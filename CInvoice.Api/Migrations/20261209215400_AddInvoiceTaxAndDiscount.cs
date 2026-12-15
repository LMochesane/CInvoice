using CInvoice.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CInvoice.Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261209215400_AddInvoiceTaxAndDiscount")]
public partial class AddInvoiceTaxAndDiscount : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "DiscountPercentage",
            table: "Invoices",
            type: "TEXT",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "TaxRate",
            table: "InvoiceItems",
            type: "TEXT",
            nullable: false,
            defaultValue: 0m);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DiscountPercentage",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "TaxRate",
            table: "InvoiceItems");
    }
}
