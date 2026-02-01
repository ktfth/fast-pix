using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FastPixBff.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthAndAuditFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Charges_Subscribers_SubscriberId",
                table: "Charges");

            migrationBuilder.DropIndex(
                name: "IX_Subscribers_CpfCnpj",
                table: "Subscribers");

            migrationBuilder.AddColumn<string>(
                name: "ConsentIpAddress",
                table: "Subscribers",
                type: "nvarchar(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ConsentedAt",
                table: "Subscribers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CpfCnpjHash",
                table: "Subscribers",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CreatedByClientId",
                table: "Charges",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Charges",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginIpAddress",
                table: "Charges",
                type: "nvarchar(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PixExpiresAt",
                table: "Charges",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ApiClients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClientId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SecretHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Scopes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastAccessAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiClients", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ChargeStatusHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChargeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ToStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChargeStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChargeStatusHistory_Charges_ChargeId",
                        column: x => x.ChargeId,
                        principalTable: "Charges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Subscribers_CpfCnpjHash",
                table: "Subscribers",
                column: "CpfCnpjHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Charges_CreatedAt",
                table: "Charges",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Charges_ExternalReference",
                table: "Charges",
                column: "ExternalReference");

            migrationBuilder.CreateIndex(
                name: "IX_Charges_Status",
                table: "Charges",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ApiClients_ClientId",
                table: "ApiClients",
                column: "ClientId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChargeStatusHistory_ChangedAt",
                table: "ChargeStatusHistory",
                column: "ChangedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ChargeStatusHistory_ChargeId",
                table: "ChargeStatusHistory",
                column: "ChargeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Charges_Subscribers_SubscriberId",
                table: "Charges",
                column: "SubscriberId",
                principalTable: "Subscribers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Charges_Subscribers_SubscriberId",
                table: "Charges");

            migrationBuilder.DropTable(
                name: "ApiClients");

            migrationBuilder.DropTable(
                name: "ChargeStatusHistory");

            migrationBuilder.DropIndex(
                name: "IX_Subscribers_CpfCnpjHash",
                table: "Subscribers");

            migrationBuilder.DropIndex(
                name: "IX_Charges_CreatedAt",
                table: "Charges");

            migrationBuilder.DropIndex(
                name: "IX_Charges_ExternalReference",
                table: "Charges");

            migrationBuilder.DropIndex(
                name: "IX_Charges_Status",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "ConsentIpAddress",
                table: "Subscribers");

            migrationBuilder.DropColumn(
                name: "ConsentedAt",
                table: "Subscribers");

            migrationBuilder.DropColumn(
                name: "CpfCnpjHash",
                table: "Subscribers");

            migrationBuilder.DropColumn(
                name: "CreatedByClientId",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "OriginIpAddress",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "PixExpiresAt",
                table: "Charges");

            migrationBuilder.CreateIndex(
                name: "IX_Subscribers_CpfCnpj",
                table: "Subscribers",
                column: "CpfCnpj",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Charges_Subscribers_SubscriberId",
                table: "Charges",
                column: "SubscriberId",
                principalTable: "Subscribers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
