using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Project.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "ProcessIds",
                incrementBy: 10);

            migrationBuilder.CreateSequence(
                name: "ValidationRequestId",
                incrementBy: 10);

            migrationBuilder.CreateTable(
                name: "Process_History",
                columns: table => new
                {
                    HistoryId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientCountryCode = table.Column<string>(type: "text", nullable: false),
                    ClientNIF = table.Column<string>(type: "text", nullable: false),
                    ClientName = table.Column<string>(type: "text", nullable: false),
                    ClientSector = table.Column<string>(type: "text", nullable: false),
                    Comments = table.Column<string>(type: "text", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreationUserId = table.Column<int>(type: "integer", nullable: false),
                    HistoryCreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Id = table.Column<int>(type: "integer", nullable: false),
                    ProcessStatusId = table.Column<int>(type: "integer", nullable: false),
                    ProcessTypeId = table.Column<int>(type: "integer", nullable: false),
                    UpdateDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdateUser = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Process_History", x => x.HistoryId);
                });

            migrationBuilder.CreateTable(
                name: "Processes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    ProcessTypeId = table.Column<int>(type: "integer", nullable: false),
                    ProcessStatusId = table.Column<int>(type: "integer", nullable: false),
                    ClientNIF = table.Column<string>(type: "text", nullable: false),
                    ClientName = table.Column<string>(type: "text", nullable: false),
                    ClientSector = table.Column<string>(type: "text", nullable: false),
                    ClientCountryCode = table.Column<string>(type: "text", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdateDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreationUserId = table.Column<int>(type: "integer", nullable: false),
                    UpdateUser = table.Column<int>(type: "integer", nullable: false),
                    Comments = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Processes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ValidationRequest_History",
                columns: table => new
                {
                    HistoryId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreationUserId = table.Column<int>(type: "integer", nullable: false),
                    DocumentId = table.Column<string>(type: "text", nullable: false),
                    HistoryCreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Id = table.Column<long>(type: "bigint", nullable: false),
                    UpdateDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdateUser = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValidationRequest_History", x => x.HistoryId);
                });

            migrationBuilder.CreateTable(
                name: "ValidationRequests",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false),
                    DocumentId = table.Column<string>(type: "text", nullable: false),
                    CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdateDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreationUserId = table.Column<int>(type: "integer", nullable: false),
                    UpdateUser = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValidationRequests", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Process_History_Id_HistoryId",
                table: "Process_History",
                columns: new[] { "Id", "HistoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_ValidationRequest_History_Id_HistoryId",
                table: "ValidationRequest_History",
                columns: new[] { "Id", "HistoryId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Process_History");

            migrationBuilder.DropTable(
                name: "Processes");

            migrationBuilder.DropTable(
                name: "ValidationRequest_History");

            migrationBuilder.DropTable(
                name: "ValidationRequests");

            migrationBuilder.DropSequence(
                name: "ProcessIds");

            migrationBuilder.DropSequence(
                name: "ValidationRequestId");
        }
    }
}
