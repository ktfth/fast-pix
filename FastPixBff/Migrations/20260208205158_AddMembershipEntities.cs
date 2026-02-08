using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FastPixBff.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Memberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Plan = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CurrentTier = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TierValidUntil = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NextReviewAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ContextualScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    ScoreConfidence = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: true),
                    ScoreCalculatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ScoreExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ScoreSource = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    LastPaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OverdueCount = table.Column<int>(type: "int", nullable: false),
                    ConsecutivePayments = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Memberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Memberships_Subscribers_SubscriberId",
                        column: x => x.SubscriberId,
                        principalTable: "Subscribers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MembershipHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MembershipId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromTier = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ToTier = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ToStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AdminId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MembershipHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MembershipHistories_Memberships_MembershipId",
                        column: x => x.MembershipId,
                        principalTable: "Memberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MembershipOverrides",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MembershipId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OverrideTier = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AdminId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AdminName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AppliedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRevoked = table.Column<bool>(type: "bit", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MembershipOverrides", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MembershipOverrides_Memberships_MembershipId",
                        column: x => x.MembershipId,
                        principalTable: "Memberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PolicyDecisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MembershipId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DecidedTier = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    InputSnapshot = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OutputSnapshot = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NextReviewAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WasApplied = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PolicyDecisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PolicyDecisions_Memberships_MembershipId",
                        column: x => x.MembershipId,
                        principalTable: "Memberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MembershipHistories_ChangedAt",
                table: "MembershipHistories",
                column: "ChangedAt");

            migrationBuilder.CreateIndex(
                name: "IX_MembershipHistories_MembershipId",
                table: "MembershipHistories",
                column: "MembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_MembershipOverrides_AppliedAt",
                table: "MembershipOverrides",
                column: "AppliedAt");

            migrationBuilder.CreateIndex(
                name: "IX_MembershipOverrides_ExpiresAt",
                table: "MembershipOverrides",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_MembershipOverrides_IsRevoked",
                table: "MembershipOverrides",
                column: "IsRevoked");

            migrationBuilder.CreateIndex(
                name: "IX_MembershipOverrides_MembershipId",
                table: "MembershipOverrides",
                column: "MembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_Memberships_CurrentTier",
                table: "Memberships",
                column: "CurrentTier");

            migrationBuilder.CreateIndex(
                name: "IX_Memberships_NextReviewAt",
                table: "Memberships",
                column: "NextReviewAt");

            migrationBuilder.CreateIndex(
                name: "IX_Memberships_Status",
                table: "Memberships",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Memberships_SubscriberId",
                table: "Memberships",
                column: "SubscriberId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PolicyDecisions_DecidedAt",
                table: "PolicyDecisions",
                column: "DecidedAt");

            migrationBuilder.CreateIndex(
                name: "IX_PolicyDecisions_MembershipId",
                table: "PolicyDecisions",
                column: "MembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_PolicyDecisions_PolicyVersion",
                table: "PolicyDecisions",
                column: "PolicyVersion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MembershipHistories");

            migrationBuilder.DropTable(
                name: "MembershipOverrides");

            migrationBuilder.DropTable(
                name: "PolicyDecisions");

            migrationBuilder.DropTable(
                name: "Memberships");
        }
    }
}
