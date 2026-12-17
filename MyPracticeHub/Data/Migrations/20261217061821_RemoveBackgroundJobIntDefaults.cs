using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyPracticeHub.Data.Migrations;

/// <inheritdoc />
public partial class _20261217061821_RemoveBackgroundJobIntDefaults : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<int>(
            name: "RetryCount",
            table: "BackgroundJobs",
            type: "int",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "int",
            oldDefaultValue: 0);

        migrationBuilder.AlterColumn<int>(
            name: "Priority",
            table: "BackgroundJobs",
            type: "int",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "int",
            oldDefaultValue: 0);

        migrationBuilder.AlterColumn<int>(
            name: "MaxRetries",
            table: "BackgroundJobs",
            type: "int",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "int",
            oldDefaultValue: 3);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<int>(
            name: "RetryCount",
            table: "BackgroundJobs",
            type: "int",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "int");

        migrationBuilder.AlterColumn<int>(
            name: "Priority",
            table: "BackgroundJobs",
            type: "int",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "int");

        migrationBuilder.AlterColumn<int>(
            name: "MaxRetries",
            table: "BackgroundJobs",
            type: "int",
            nullable: false,
            defaultValue: 3,
            oldClrType: typeof(int),
            oldType: "int");
    }
}
