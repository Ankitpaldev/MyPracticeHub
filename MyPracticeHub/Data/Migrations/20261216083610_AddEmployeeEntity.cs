using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyPracticeHub.Data.Migrations;

/// <inheritdoc />
public partial class _20261216083610_AddEmployeeEntity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Employees",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                PhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Department = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Designation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Salary = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                JoiningDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Employees", x => x.Id);
                table.CheckConstraint("CK_Employees_Salary", "[Salary] >= 0");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Employees_Department",
            table: "Employees",
            column: "Department");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_Email",
            table: "Employees",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Employees_FullName",
            table: "Employees",
            column: "FullName");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_Status",
            table: "Employees",
            column: "Status");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Employees");
    }
}
