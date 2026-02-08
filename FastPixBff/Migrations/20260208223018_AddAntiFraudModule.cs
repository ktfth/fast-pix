using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FastPixBff.Migrations
{
    /// <inheritdoc />
    public partial class AddAntiFraudModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActiveControls",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ControlId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ParametersJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AppliedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActiveControls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActiveControls_Subscribers_SubscriberId",
                        column: x => x.SubscriberId,
                        principalTable: "Subscribers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Claims",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ValueJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DeclaredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerificationMethod = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Claims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Claims_Subscribers_SubscriberId",
                        column: x => x.SubscriberId,
                        principalTable: "Subscribers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CooldownTrackers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastActionAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CooldownUntil = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CooldownTrackers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CooldownTrackers_Subscribers_SubscriberId",
                        column: x => x.SubscriberId,
                        principalTable: "Subscribers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PolicyVersions",
                columns: table => new
                {
                    Version = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfigurationJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ChangeDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PolicyVersions", x => x.Version);
                });

            migrationBuilder.CreateTable(
                name: "PrivateScores",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    CalculatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FactorsJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivateScores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrivateScores_Subscribers_SubscriberId",
                        column: x => x.SubscriberId,
                        principalTable: "Subscribers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RiskEvaluations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EvaluatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResultLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TriggerReason = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    InputSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OutputSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PolicyVersion = table.Column<int>(type: "int", nullable: false),
                    ReasonCodes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ConfidenceScore = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    AuditHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    PreviousHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RiskEvaluations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RiskEvaluations_Subscribers_SubscriberId",
                        column: x => x.SubscriberId,
                        principalTable: "Subscribers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RiskProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Level = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PolicyVersion = table.Column<int>(type: "int", nullable: false),
                    EvaluatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActiveControlsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecommendedActionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReasonCodesInternal = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ConfidenceScore = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    EvaluationTraceJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsExpired = table.Column<bool>(type: "bit", nullable: false),
                    IsAnonymized = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RiskProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RiskProfiles_Subscribers_SubscriberId",
                        column: x => x.SubscriberId,
                        principalTable: "Subscribers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Signals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AbstractValue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CapturedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsExpired = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Signals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Signals_Subscribers_SubscriberId",
                        column: x => x.SubscriberId,
                        principalTable: "Subscribers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProofOfReserves",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BelvoLinkId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    VerifiedCapacity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsValid = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProofOfReserves", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProofOfReserves_Claims_ClaimId",
                        column: x => x.ClaimId,
                        principalTable: "Claims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ProofOfReserves_Subscribers_SubscriberId",
                        column: x => x.SubscriberId,
                        principalTable: "Subscribers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActiveControls_ControlId",
                table: "ActiveControls",
                column: "ControlId");

            migrationBuilder.CreateIndex(
                name: "IX_ActiveControls_SubscriberId_IsActive",
                table: "ActiveControls",
                columns: new[] { "SubscriberId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Claims_SubscriberId",
                table: "Claims",
                column: "SubscriberId");

            migrationBuilder.CreateIndex(
                name: "IX_Claims_SubscriberId_Type",
                table: "Claims",
                columns: new[] { "SubscriberId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_CooldownTrackers_CooldownUntil",
                table: "CooldownTrackers",
                column: "CooldownUntil");

            migrationBuilder.CreateIndex(
                name: "IX_CooldownTrackers_SubscriberId_ActionType",
                table: "CooldownTrackers",
                columns: new[] { "SubscriberId", "ActionType" });

            migrationBuilder.CreateIndex(
                name: "IX_PolicyVersions_EffectiveFrom",
                table: "PolicyVersions",
                column: "EffectiveFrom");

            migrationBuilder.CreateIndex(
                name: "IX_PolicyVersions_IsActive",
                table: "PolicyVersions",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_PrivateScores_ExpiresAt",
                table: "PrivateScores",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_PrivateScores_SubscriberId",
                table: "PrivateScores",
                column: "SubscriberId");

            migrationBuilder.CreateIndex(
                name: "IX_ProofOfReserves_ClaimId",
                table: "ProofOfReserves",
                column: "ClaimId");

            migrationBuilder.CreateIndex(
                name: "IX_ProofOfReserves_SubscriberId",
                table: "ProofOfReserves",
                column: "SubscriberId");

            migrationBuilder.CreateIndex(
                name: "IX_ProofOfReserves_SubscriberId_IsValid",
                table: "ProofOfReserves",
                columns: new[] { "SubscriberId", "IsValid" });

            migrationBuilder.CreateIndex(
                name: "IX_ProofOfReserves_ValidUntil",
                table: "ProofOfReserves",
                column: "ValidUntil");

            migrationBuilder.CreateIndex(
                name: "IX_RiskEvaluations_EvaluatedAt",
                table: "RiskEvaluations",
                column: "EvaluatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_RiskEvaluations_SubscriberId",
                table: "RiskEvaluations",
                column: "SubscriberId");

            migrationBuilder.CreateIndex(
                name: "IX_RiskProfiles_ExpiresAt",
                table: "RiskProfiles",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_RiskProfiles_SubscriberId",
                table: "RiskProfiles",
                column: "SubscriberId");

            migrationBuilder.CreateIndex(
                name: "IX_RiskProfiles_SubscriberId_IsExpired",
                table: "RiskProfiles",
                columns: new[] { "SubscriberId", "IsExpired" });

            migrationBuilder.CreateIndex(
                name: "IX_Signals_ExpiresAt",
                table: "Signals",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_Signals_SubscriberId_IsExpired",
                table: "Signals",
                columns: new[] { "SubscriberId", "IsExpired" });

            migrationBuilder.CreateIndex(
                name: "IX_Signals_SubscriberId_Type",
                table: "Signals",
                columns: new[] { "SubscriberId", "Type" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActiveControls");

            migrationBuilder.DropTable(
                name: "CooldownTrackers");

            migrationBuilder.DropTable(
                name: "PolicyVersions");

            migrationBuilder.DropTable(
                name: "PrivateScores");

            migrationBuilder.DropTable(
                name: "ProofOfReserves");

            migrationBuilder.DropTable(
                name: "RiskEvaluations");

            migrationBuilder.DropTable(
                name: "RiskProfiles");

            migrationBuilder.DropTable(
                name: "Signals");

            migrationBuilder.DropTable(
                name: "Claims");
        }
    }
}
