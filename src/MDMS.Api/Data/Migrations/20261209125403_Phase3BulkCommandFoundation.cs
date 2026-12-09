using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MDMS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase3BulkCommandFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bulk_command_requests",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RequestNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RequestedById = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ZoneId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CommandType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TotalCommands = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bulk_command_requests", x => x.Id);
                    table.CheckConstraint("CK_bulk_command_requests_total", "\"TotalCommands\" > 0");
                    table.CheckConstraint("CK_bulk_command_requests_type", "\"CommandType\" IN ('PingMeter', 'RequestLatestReading')");
                    table.ForeignKey(
                        name: "FK_bulk_command_requests_users_RequestedById",
                        column: x => x.RequestedById,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulk_command_requests_zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "meter_commands",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BulkCommandRequestId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    MeterId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ZoneId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CommandType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    MaxAttempts = table.Column<int>(type: "integer", nullable: false),
                    WorkerId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ProcessingToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    LeaseExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResultJson = table.Column<string>(type: "jsonb", nullable: true),
                    ErrorCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    QueuedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meter_commands", x => x.Id);
                    table.CheckConstraint("CK_meter_commands_attempts", "\"AttemptCount\" >= 0 AND \"MaxAttempts\" > 0 AND \"AttemptCount\" <= \"MaxAttempts\"");
                    table.CheckConstraint("CK_meter_commands_completion", "(\"Status\" IN ('Succeeded', 'Failed') AND \"CompletedAt\" IS NOT NULL) OR (\"Status\" IN ('Pending', 'Queued', 'Processing') AND \"CompletedAt\" IS NULL)");
                    table.CheckConstraint("CK_meter_commands_processing_lease", "\"Status\" <> 'Processing' OR (\"WorkerId\" IS NOT NULL AND \"ProcessingToken\" IS NOT NULL AND \"LeaseExpiresAt\" IS NOT NULL)");
                    table.CheckConstraint("CK_meter_commands_status", "\"Status\" IN ('Pending', 'Queued', 'Processing', 'Succeeded', 'Failed')");
                    table.CheckConstraint("CK_meter_commands_type", "\"CommandType\" IN ('PingMeter', 'RequestLatestReading')");
                    table.ForeignKey(
                        name: "FK_meter_commands_bulk_command_requests_BulkCommandRequestId",
                        column: x => x.BulkCommandRequestId,
                        principalTable: "bulk_command_requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_meter_commands_meters_MeterId",
                        column: x => x.MeterId,
                        principalTable: "meters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_meter_commands_zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "command_outbox_messages",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    MeterCommandId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    MessageType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PayloadJson = table.Column<string>(type: "jsonb", nullable: false),
                    PublishAttempts = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AvailableAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PublisherId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PublishToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    LeaseExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_command_outbox_messages", x => x.Id);
                    table.CheckConstraint("CK_command_outbox_publish_attempts", "\"PublishAttempts\" >= 0");
                    table.ForeignKey(
                        name: "FK_command_outbox_messages_meter_commands_MeterCommandId",
                        column: x => x.MeterCommandId,
                        principalTable: "meter_commands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bulk_command_requests_CreatedAt",
                table: "bulk_command_requests",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_bulk_command_requests_RequestedById_CreatedAt",
                table: "bulk_command_requests",
                columns: new[] { "RequestedById", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_bulk_command_requests_RequestedById_IdempotencyKey",
                table: "bulk_command_requests",
                columns: new[] { "RequestedById", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bulk_command_requests_RequestNumber",
                table: "bulk_command_requests",
                column: "RequestNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bulk_command_requests_ZoneId_CreatedAt",
                table: "bulk_command_requests",
                columns: new[] { "ZoneId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_command_outbox_messages_AvailableAt_CreatedAt",
                table: "command_outbox_messages",
                columns: new[] { "AvailableAt", "CreatedAt" },
                filter: "\"PublishedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_command_outbox_messages_LeaseExpiresAt",
                table: "command_outbox_messages",
                column: "LeaseExpiresAt",
                filter: "\"PublishedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_command_outbox_messages_MeterCommandId_MessageType",
                table: "command_outbox_messages",
                columns: new[] { "MeterCommandId", "MessageType" },
                unique: true,
                filter: "\"PublishedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_command_outbox_messages_PublishedAt_CreatedAt",
                table: "command_outbox_messages",
                columns: new[] { "PublishedAt", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_meter_commands_BulkCommandRequestId_MeterId",
                table: "meter_commands",
                columns: new[] { "BulkCommandRequestId", "MeterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_meter_commands_BulkCommandRequestId_Status",
                table: "meter_commands",
                columns: new[] { "BulkCommandRequestId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_meter_commands_MeterId_CreatedAt",
                table: "meter_commands",
                columns: new[] { "MeterId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_meter_commands_Status_LeaseExpiresAt",
                table: "meter_commands",
                columns: new[] { "Status", "LeaseExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_meter_commands_Status_NextAttemptAt",
                table: "meter_commands",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_meter_commands_ZoneId_Status_CreatedAt",
                table: "meter_commands",
                columns: new[] { "ZoneId", "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "command_outbox_messages");

            migrationBuilder.DropTable(
                name: "meter_commands");

            migrationBuilder.DropTable(
                name: "bulk_command_requests");
        }
    }
}
