using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Uyteck.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase12_MultiBranchPrinters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "printers",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    printer_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    connection_info = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    branch_id = table.Column<int>(type: "integer", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("printers_pkey", x => x.id);
                    table.ForeignKey(
                        name: "printers_branch_id_fkey",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_transfers",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    from_branch_id = table.Column<int>(type: "integer", nullable: false),
                    to_branch_id = table.Column<int>(type: "integer", nullable: false),
                    from_raw_material_id = table.Column<int>(type: "integer", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(10,3)", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'PENDING'::character varying"),
                    requested_by_user_id = table.Column<int>(type: "integer", nullable: false),
                    approved_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    transfer_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    received_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("stock_transfers_pkey", x => x.id);
                    table.ForeignKey(
                        name: "stock_transfers_approved_by_user_id_fkey",
                        column: x => x.approved_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "stock_transfers_from_branch_id_fkey",
                        column: x => x.from_branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "stock_transfers_from_raw_material_id_fkey",
                        column: x => x.from_raw_material_id,
                        principalTable: "raw_materials",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "stock_transfers_requested_by_user_id_fkey",
                        column: x => x.requested_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "stock_transfers_to_branch_id_fkey",
                        column: x => x.to_branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "print_jobs",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    printer_id = table.Column<int>(type: "integer", nullable: true),
                    document_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reference_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    reference_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'QUEUED'::character varying"),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("print_jobs_pkey", x => x.id);
                    table.ForeignKey(
                        name: "print_jobs_printer_id_fkey",
                        column: x => x.printer_id,
                        principalTable: "printers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "idx_print_jobs_printer_id",
                table: "print_jobs",
                column: "printer_id");

            migrationBuilder.CreateIndex(
                name: "idx_print_jobs_reference",
                table: "print_jobs",
                columns: new[] { "reference_type", "reference_id" });

            migrationBuilder.CreateIndex(
                name: "idx_print_jobs_status",
                table: "print_jobs",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "idx_printers_branch_id",
                table: "printers",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "idx_printers_is_deleted",
                table: "printers",
                column: "is_deleted");

            migrationBuilder.CreateIndex(
                name: "idx_printers_printer_type",
                table: "printers",
                column: "printer_type");

            migrationBuilder.CreateIndex(
                name: "idx_stock_transfers_from_branch_id",
                table: "stock_transfers",
                column: "from_branch_id");

            migrationBuilder.CreateIndex(
                name: "idx_stock_transfers_status",
                table: "stock_transfers",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "idx_stock_transfers_to_branch_id",
                table: "stock_transfers",
                column: "to_branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_approved_by_user_id",
                table: "stock_transfers",
                column: "approved_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_from_raw_material_id",
                table: "stock_transfers",
                column: "from_raw_material_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_requested_by_user_id",
                table: "stock_transfers",
                column: "requested_by_user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "print_jobs");

            migrationBuilder.DropTable(
                name: "stock_transfers");

            migrationBuilder.DropTable(
                name: "printers");
        }
    }
}
