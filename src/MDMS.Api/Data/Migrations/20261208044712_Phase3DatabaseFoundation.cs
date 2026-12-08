using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MDMS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase3DatabaseFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_bills_MeterId",
                table: "bills");

            migrationBuilder.DropIndex(
                name: "IX_alerts_MeterId",
                table: "alerts");

            migrationBuilder.AddColumn<decimal>(
                name: "EnergyCharge",
                table: "bills",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FixedCharge",
                table: "bills",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "GeneratedAt",
                table: "bills",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GeneratedById",
                table: "bills",
                type: "character varying(64)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LateFee",
                table: "bills",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "LateFeeAppliedAt",
                table: "bills",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Slab1Charge",
                table: "bills",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Slab1Units",
                table: "bills",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Slab2Charge",
                table: "bills",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Slab2Units",
                table: "bills",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Slab3Charge",
                table: "bills",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Slab3Units",
                table: "bills",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TariffVersion",
                table: "bills",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxAmount",
                table: "bills",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EnergyCharge",
                table: "bill_days",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FixedCharge",
                table: "bill_days",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LateFee",
                table: "bill_days",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxAmount",
                table: "bill_days",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AcknowledgedAt",
                table: "alerts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AcknowledgedById",
                table: "alerts",
                type: "character varying(64)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAutomaticallyGenerated",
                table: "alerts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastDetectedAt",
                table: "alerts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ObservedValue",
                table: "alerts",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionNote",
                table: "alerts",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolvedById",
                table: "alerts",
                type: "character varying(64)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RuleKey",
                table: "alerts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ThresholdValue",
                table: "alerts",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "customer_budgets",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UserId = table.Column<string>(type: "character varying(64)", nullable: false),
                    MonthStart = table.Column<DateOnly>(type: "date", nullable: false),
                    MonthlyLimit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    WarningPercentage = table.Column<int>(type: "integer", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    WarningNotifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExceededNotifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_budgets", x => x.Id);
                    table.CheckConstraint("ck_customer_budgets_limit", "\"MonthlyLimit\" > 0");
                    table.CheckConstraint("ck_customer_budgets_month", "EXTRACT(DAY FROM \"MonthStart\") = 1");
                    table.CheckConstraint("ck_customer_budgets_warning", "\"WarningPercentage\" BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "FK_customer_budgets_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_orders",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BillId = table.Column<string>(type: "character varying(64)", nullable: false),
                    RequestedById = table.Column<string>(type: "character varying(64)", nullable: false),
                    RazorpayOrderId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Receipt = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AmountInPaise = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IsTestMode = table.Column<bool>(type: "boolean", nullable: false),
                    FailureReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_orders", x => x.Id);
                    table.UniqueConstraint("AK_payment_orders_Id_BillId", x => new { x.Id, x.BillId });
                    table.CheckConstraint("ck_payment_orders_amount", "\"Amount\" > 0 AND\r\n\"AmountInPaise\" > 0 AND\r\n\"AmountInPaise\" = \"Amount\" * 100");
                    table.CheckConstraint("ck_payment_orders_currency", "\"Currency\" = 'INR'");
                    table.CheckConstraint("ck_payment_orders_test_mode", "\"IsTestMode\" = TRUE");
                    table.ForeignKey(
                        name: "FK_payment_orders_bills_BillId",
                        column: x => x.BillId,
                        principalTable: "bills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payment_orders_users_RequestedById",
                        column: x => x.RequestedById,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_webhook_events",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProviderEventId = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RazorpayOrderId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RazorpayPaymentId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PayloadHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ProcessingAttempts = table.Column<int>(type: "integer", nullable: false),
                    ErrorMessage = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_webhook_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                columns: table => new
                {
                    Role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    PermissionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsAllowed = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedById = table.Column<string>(type: "character varying(64)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permissions", x => new { x.Role, x.PermissionKey });
                    table.ForeignKey(
                        name: "FK_role_permissions_users_UpdatedById",
                        column: x => x.UpdatedById,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "scheduled_job_executions",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    JobName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ExecutionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    ProcessedCount = table.Column<int>(type: "integer", nullable: false),
                    ErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LeaseExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    WorkerId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scheduled_job_executions", x => x.Id);
                    table.CheckConstraint("ck_scheduled_jobs_counts", "\"AttemptCount\" > 0 AND\r\n\"ProcessedCount\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PaymentOrderId = table.Column<string>(type: "character varying(64)", nullable: false),
                    BillId = table.Column<string>(type: "character varying(64)", nullable: false),
                    RazorpayPaymentId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ReceiptNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AmountInPaise = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Method = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsTestMode = table.Column<bool>(type: "boolean", nullable: false),
                    SignatureVerified = table.Column<bool>(type: "boolean", nullable: false),
                    SettlesBill = table.Column<bool>(type: "boolean", nullable: false),
                    FailureCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    FailureReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CapturedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payments", x => x.Id);
                    table.CheckConstraint("ck_payments_amount", "\"Amount\" > 0 AND\r\n\"AmountInPaise\" > 0 AND\r\n\"AmountInPaise\" = \"Amount\" * 100");
                    table.CheckConstraint("ck_payments_currency", "\"Currency\" = 'INR'");
                    table.CheckConstraint("ck_payments_settlement", "\"SettlesBill\" = FALSE OR\r\n(\r\n    \"Status\" IN ('Captured', 'Refunded') AND\r\n    \"SignatureVerified\" = TRUE AND\r\n    \"CapturedAt\" IS NOT NULL AND\r\n    \"VerifiedAt\" IS NOT NULL\r\n)");
                    table.CheckConstraint("ck_payments_test_mode", "\"IsTestMode\" = TRUE");
                    table.ForeignKey(
                        name: "FK_payments_bills_BillId",
                        column: x => x.BillId,
                        principalTable: "bills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payments_payment_orders_PaymentOrderId_BillId",
                        columns: x => new { x.PaymentOrderId, x.BillId },
                        principalTable: "payment_orders",
                        principalColumns: new[] { "Id", "BillId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bills_GeneratedById",
                table: "bills",
                column: "GeneratedById");

            migrationBuilder.CreateIndex(
                name: "IX_bills_MeterId_PeriodStart",
                table: "bills",
                columns: new[] { "MeterId", "PeriodStart" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bills_Status_DueDate",
                table: "bills",
                columns: new[] { "Status", "DueDate" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_bills_phase3_charges",
                table: "bills",
                sql: "\"LateFee\" >= 0 AND\r\n(\"EnergyCharge\" IS NULL OR \"EnergyCharge\" >= 0) AND\r\n(\"FixedCharge\" IS NULL OR \"FixedCharge\" >= 0) AND\r\n(\"TaxAmount\" IS NULL OR \"TaxAmount\" >= 0)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bills_phase3_total",
                table: "bills",
                sql: "\"TariffVersion\" IS NULL OR\r\n(\r\n    \"EnergyCharge\" IS NOT NULL AND\r\n    \"FixedCharge\" IS NOT NULL AND\r\n    \"TaxAmount\" IS NOT NULL AND\r\n    \"Amount\" =\r\n        \"EnergyCharge\" +\r\n        \"FixedCharge\" +\r\n        \"TaxAmount\" +\r\n        \"LateFee\"\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bill_days_phase3_total",
                table: "bill_days",
                sql: "(\r\n    \"EnergyCharge\" IS NULL AND\r\n    \"FixedCharge\" IS NULL AND\r\n    \"TaxAmount\" IS NULL AND\r\n    \"LateFee\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"EnergyCharge\" IS NOT NULL AND\r\n    \"FixedCharge\" IS NOT NULL AND\r\n    \"TaxAmount\" IS NOT NULL AND\r\n    \"LateFee\" IS NOT NULL AND\r\n    \"Cost\" =\r\n        \"EnergyCharge\" +\r\n        \"FixedCharge\" +\r\n        \"TaxAmount\" +\r\n        \"LateFee\"\r\n)");

            migrationBuilder.CreateIndex(
                name: "IX_alerts_AcknowledgedById",
                table: "alerts",
                column: "AcknowledgedById");

            migrationBuilder.CreateIndex(
                name: "IX_alerts_MeterId_RuleKey",
                table: "alerts",
                columns: new[] { "MeterId", "RuleKey" },
                unique: true,
                filter: "\"MeterId\" IS NOT NULL AND \"RuleKey\" IS NOT NULL AND \"Status\" IN ('Open', 'Acknowledged')");

            migrationBuilder.CreateIndex(
                name: "IX_alerts_ResolvedById",
                table: "alerts",
                column: "ResolvedById");

            migrationBuilder.CreateIndex(
                name: "IX_alerts_ZoneId_Status_Severity",
                table: "alerts",
                columns: new[] { "ZoneId", "Status", "Severity" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_budgets_UserId_MonthStart",
                table: "customer_budgets",
                columns: new[] { "UserId", "MonthStart" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_orders_BillId",
                table: "payment_orders",
                column: "BillId",
                unique: true,
                filter: "\"Status\" IN ('Creating', 'Created', 'Attempted', 'RequiresReconciliation')");

            migrationBuilder.CreateIndex(
                name: "IX_payment_orders_BillId_Status",
                table: "payment_orders",
                columns: new[] { "BillId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_orders_IdempotencyKey",
                table: "payment_orders",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_orders_RazorpayOrderId",
                table: "payment_orders",
                column: "RazorpayOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_orders_Receipt",
                table: "payment_orders",
                column: "Receipt",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_orders_RequestedById",
                table: "payment_orders",
                column: "RequestedById");

            migrationBuilder.CreateIndex(
                name: "IX_payment_webhook_events_ProviderEventId",
                table: "payment_webhook_events",
                column: "ProviderEventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_webhook_events_RazorpayOrderId",
                table: "payment_webhook_events",
                column: "RazorpayOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_payment_webhook_events_RazorpayPaymentId",
                table: "payment_webhook_events",
                column: "RazorpayPaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_payment_webhook_events_Status_ReceivedAt",
                table: "payment_webhook_events",
                columns: new[] { "Status", "ReceivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_payments_BillId",
                table: "payments",
                column: "BillId",
                unique: true,
                filter: "\"SettlesBill\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_payments_PaymentOrderId_BillId",
                table: "payments",
                columns: new[] { "PaymentOrderId", "BillId" });

            migrationBuilder.CreateIndex(
                name: "IX_payments_RazorpayPaymentId",
                table: "payments",
                column: "RazorpayPaymentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payments_ReceiptNumber",
                table: "payments",
                column: "ReceiptNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payments_Status_CreatedAt",
                table: "payments",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_UpdatedById",
                table: "role_permissions",
                column: "UpdatedById");

            migrationBuilder.CreateIndex(
                name: "IX_scheduled_job_executions_JobName_ExecutionKey",
                table: "scheduled_job_executions",
                columns: new[] { "JobName", "ExecutionKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_scheduled_job_executions_Status_LeaseExpiresAt",
                table: "scheduled_job_executions",
                columns: new[] { "Status", "LeaseExpiresAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_alerts_users_AcknowledgedById",
                table: "alerts",
                column: "AcknowledgedById",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_alerts_users_ResolvedById",
                table: "alerts",
                column: "ResolvedById",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_bills_users_GeneratedById",
                table: "bills",
                column: "GeneratedById",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_alerts_users_AcknowledgedById",
                table: "alerts");

            migrationBuilder.DropForeignKey(
                name: "FK_alerts_users_ResolvedById",
                table: "alerts");

            migrationBuilder.DropForeignKey(
                name: "FK_bills_users_GeneratedById",
                table: "bills");

            migrationBuilder.DropTable(
                name: "customer_budgets");

            migrationBuilder.DropTable(
                name: "payment_webhook_events");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "role_permissions");

            migrationBuilder.DropTable(
                name: "scheduled_job_executions");

            migrationBuilder.DropTable(
                name: "payment_orders");

            migrationBuilder.DropIndex(
                name: "IX_bills_GeneratedById",
                table: "bills");

            migrationBuilder.DropIndex(
                name: "IX_bills_MeterId_PeriodStart",
                table: "bills");

            migrationBuilder.DropIndex(
                name: "IX_bills_Status_DueDate",
                table: "bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bills_phase3_charges",
                table: "bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bills_phase3_total",
                table: "bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bill_days_phase3_total",
                table: "bill_days");

            migrationBuilder.DropIndex(
                name: "IX_alerts_AcknowledgedById",
                table: "alerts");

            migrationBuilder.DropIndex(
                name: "IX_alerts_MeterId_RuleKey",
                table: "alerts");

            migrationBuilder.DropIndex(
                name: "IX_alerts_ResolvedById",
                table: "alerts");

            migrationBuilder.DropIndex(
                name: "IX_alerts_ZoneId_Status_Severity",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "EnergyCharge",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "FixedCharge",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "GeneratedAt",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "GeneratedById",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "LateFee",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "LateFeeAppliedAt",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "Slab1Charge",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "Slab1Units",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "Slab2Charge",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "Slab2Units",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "Slab3Charge",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "Slab3Units",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "TariffVersion",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "TaxAmount",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "EnergyCharge",
                table: "bill_days");

            migrationBuilder.DropColumn(
                name: "FixedCharge",
                table: "bill_days");

            migrationBuilder.DropColumn(
                name: "LateFee",
                table: "bill_days");

            migrationBuilder.DropColumn(
                name: "TaxAmount",
                table: "bill_days");

            migrationBuilder.DropColumn(
                name: "AcknowledgedAt",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "AcknowledgedById",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "IsAutomaticallyGenerated",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "LastDetectedAt",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "ObservedValue",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "ResolutionNote",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "ResolvedById",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "RuleKey",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "ThresholdValue",
                table: "alerts");

            migrationBuilder.CreateIndex(
                name: "IX_bills_MeterId",
                table: "bills",
                column: "MeterId");

            migrationBuilder.CreateIndex(
                name: "IX_alerts_MeterId",
                table: "alerts",
                column: "MeterId");
        }
    }
}
