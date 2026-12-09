using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MDMS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase3CommandReliability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "AttemptCount",
                table: "meter_commands",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<long>(
                name: "ExecutionDurationMs",
                table: "meter_commands",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "bulk_command_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartedAt",
                table: "bulk_command_requests",
                type: "timestamp with time zone",
                nullable: true);


            migrationBuilder.Sql(
                """
                UPDATE meter_commands
                SET "ExecutionDurationMs" =
                    GREATEST(0, FLOOR(EXTRACT(EPOCH FROM ("CompletedAt" - "StartedAt")) * 1000))::bigint
                WHERE "StartedAt" IS NOT NULL AND "CompletedAt" IS NOT NULL;

                UPDATE bulk_command_requests AS request
                SET "StartedAt" = commands.first_start,
                    "CompletedAt" = CASE
                        WHEN commands.completed_count = request."TotalCommands" THEN commands.last_completion
                    END
                FROM (
                    SELECT "BulkCommandRequestId",
                        MIN("StartedAt") AS first_start,
                        MAX("CompletedAt") AS last_completion,
                        COUNT("CompletedAt") AS completed_count
                    FROM meter_commands
                    GROUP BY "BulkCommandRequestId"
                ) AS commands
                WHERE request."Id" = commands."BulkCommandRequestId"
                    AND (commands.first_start IS NOT NULL OR commands.completed_count > 0);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExecutionDurationMs",
                table: "meter_commands");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "bulk_command_requests");

            migrationBuilder.DropColumn(
                name: "StartedAt",
                table: "bulk_command_requests");

            migrationBuilder.AlterColumn<int>(
                name: "AttemptCount",
                table: "meter_commands",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 0);
        }
    }
}
