using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MDMS.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MdmsDbContext))]
[Migration("20261208130000_AddImportTypeToImportJobs")]
public sealed partial class AddImportTypeToImportJobs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ImportType",
            table: "ImportJobs",
            type: "character varying(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ImportType", table: "ImportJobs");
    }
}

