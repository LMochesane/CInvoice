using CInvoice.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CInvoice.Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261210185900_InvoiceLevelTax")]
public partial class InvoiceLevelTax : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "TaxRate",
            table: "Invoices",
            type: "TEXT",
            nullable: false,
            defaultValue: 15m);

        migrationBuilder.Sql(
            "ALTER TABLE \"InvoiceItems\" DROP COLUMN \"TaxRate\";");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "TaxRate",
            table: "InvoiceItems",
            type: "TEXT",
            nullable: false,
            defaultValue: 15m);

        migrationBuilder.Sql(
            "ALTER TABLE \"Invoices\" DROP COLUMN \"TaxRate\";");
    }
}
