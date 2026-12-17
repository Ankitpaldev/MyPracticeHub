using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyPracticeHub.Data.Migrations;

/// <inheritdoc />
public partial class _20261217064251_ChangeBackgroundJobIdToInt : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "BackgroundJobs");

        migrationBuilder.CreateTable(
            name: "BackgroundJobs",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                JobType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Priority = table.Column<int>(type: "int", nullable: false),
                RetryCount = table.Column<int>(type: "int", nullable: false),
                MaxRetries = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                NextRetryAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                LastError = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                IdempotencyKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                LockedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                LockedUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                CancellationRequested = table.Column<bool>(type: "bit", nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BackgroundJobs", x => x.Id);
                table.CheckConstraint("CK_BackgroundJobs_MaxRetries", "[MaxRetries] >= 0");
                table.CheckConstraint("CK_BackgroundJobs_Priority", "[Priority] >= 0 AND [Priority] <= 100");
                table.CheckConstraint("CK_BackgroundJobs_RetryCount", "[RetryCount] >= 0");
            });

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_CorrelationId",
            table: "BackgroundJobs",
            column: "CorrelationId");

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_CreatedAt",
            table: "BackgroundJobs",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_Dequeue",
            table: "BackgroundJobs",
            columns: new[] { "Status", "NextRetryAt", "Priority", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_IdempotencyKey",
            table: "BackgroundJobs",
            column: "IdempotencyKey",
            unique: true,
            filter: "[IdempotencyKey] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_JobType",
            table: "BackgroundJobs",
            column: "JobType");

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_LockedUntil",
            table: "BackgroundJobs",
            columns: new[] { "Status", "LockedUntil" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "BackgroundJobs");

        migrationBuilder.CreateTable(
            name: "BackgroundJobs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                JobType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Priority = table.Column<int>(type: "int", nullable: false),
                RetryCount = table.Column<int>(type: "int", nullable: false),
                MaxRetries = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                NextRetryAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                LastError = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                IdempotencyKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                LockedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                LockedUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                CancellationRequested = table.Column<bool>(type: "bit", nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BackgroundJobs", x => x.Id);
                table.CheckConstraint("CK_BackgroundJobs_MaxRetries", "[MaxRetries] >= 0");
                table.CheckConstraint("CK_BackgroundJobs_Priority", "[Priority] >= 0 AND [Priority] <= 100");
                table.CheckConstraint("CK_BackgroundJobs_RetryCount", "[RetryCount] >= 0");
            });

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_CorrelationId",
            table: "BackgroundJobs",
            column: "CorrelationId");

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_CreatedAt",
            table: "BackgroundJobs",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_Dequeue",
            table: "BackgroundJobs",
            columns: new[] { "Status", "NextRetryAt", "Priority", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_IdempotencyKey",
            table: "BackgroundJobs",
            column: "IdempotencyKey",
            unique: true,
            filter: "[IdempotencyKey] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_JobType",
            table: "BackgroundJobs",
            column: "JobType");

        migrationBuilder.CreateIndex(
            name: "IX_BackgroundJobs_LockedUntil",
            table: "BackgroundJobs",
            columns: new[] { "Status", "LockedUntil" });
    }
}
