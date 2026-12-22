using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cognantic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class P01SecureClinicFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Patients_UserId_Id",
                schema: "Cognantic",
                table: "Patients",
                columns: new[] { "UserId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Clinician_UserId_Id",
                schema: "Cognantic",
                table: "Clinician",
                columns: new[] { "UserId", "Id" });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RequiresEnrollment = table.Column<bool>(type: "bit", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Organizations",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organizations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                schema: "Cognantic",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                schema: "Cognantic",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthSessions",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdentityUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IssuedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthSessions", x => x.Id);
                    table.CheckConstraint("CK_AuthSession_Expiry", "[ExpiresAtUtc] > [IssuedAtUtc]");
                    table.CheckConstraint("CK_AuthSession_Revocation", "[RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [IssuedAtUtc]");
                    table.ForeignKey(
                        name: "FK_AuthSessions_AspNetUsers_IdentityUserId",
                        column: x => x.IdentityUserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LegacyIdentityMappings",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LegacyUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdentityUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LegacyPatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LegacyClinicianId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyIdentityMappings", x => x.Id);
                    table.CheckConstraint("CK_LegacyIdentity_Status", "[Status] IN (0, 1, 2)");
                    table.CheckConstraint("CK_LegacyIdentity_Verification", "[Status] <> 1 OR ([IdentityUserId] IS NOT NULL AND [VerifiedAtUtc] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_LegacyIdentityMappings_AspNetUsers_IdentityUserId",
                        column: x => x.IdentityUserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyIdentityMappings_Clinician_LegacyUserId_LegacyClinicianId",
                        columns: x => new { x.LegacyUserId, x.LegacyClinicianId },
                        principalSchema: "Cognantic",
                        principalTable: "Clinician",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyIdentityMappings_Patients_LegacyUserId_LegacyPatientId",
                        columns: x => new { x.LegacyUserId, x.LegacyPatientId },
                        principalSchema: "Cognantic",
                        principalTable: "Patients",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyIdentityMappings_Users_LegacyUserId",
                        column: x => x.LegacyUserId,
                        principalSchema: "Cognantic",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Branches",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Branches", x => x.Id);
                    table.UniqueConstraint("AK_Branches_OrganizationId_Id", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_Branches_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "Cognantic",
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicianProfiles",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdentityUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicianProfiles", x => x.Id);
                    table.UniqueConstraint("AK_ClinicianProfiles_OrganizationId_Id", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_ClinicianProfiles_AspNetUsers_IdentityUserId",
                        column: x => x.IdentityUserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicianProfiles_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "Cognantic",
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicPatientIdentities",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdentityUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LegacyPatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicPatientIdentities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClinicPatientIdentities_AspNetUsers_IdentityUserId",
                        column: x => x.IdentityUserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicPatientIdentities_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "Cognantic",
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicPatientIdentities_Patients_LegacyPatientId",
                        column: x => x.LegacyPatientId,
                        principalSchema: "Cognantic",
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecoveryChallenges",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdentityUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LegacyIdentityMappingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Purpose = table.Column<int>(type: "int", nullable: false),
                    TokenDigest = table.Column<byte[]>(type: "varbinary(32)", nullable: false),
                    IssuedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ConsumedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FailedAttempts = table.Column<int>(type: "int", nullable: false),
                    AttemptLimit = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecoveryChallenges", x => x.Id);
                    table.CheckConstraint("CK_RecoveryChallenge_Attempts", "[AttemptLimit] > 0 AND [FailedAttempts] >= 0 AND [FailedAttempts] <= [AttemptLimit]");
                    table.CheckConstraint("CK_RecoveryChallenge_Digest", "DATALENGTH([TokenDigest]) = 32");
                    table.CheckConstraint("CK_RecoveryChallenge_Expiry", "[ExpiresAtUtc] > [IssuedAtUtc]");
                    table.CheckConstraint("CK_RecoveryChallenge_Purpose", "([Purpose] IN (1, 2) AND [LegacyIdentityMappingId] IS NULL) OR ([Purpose] = 3 AND [LegacyIdentityMappingId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_RecoveryChallenges_AspNetUsers_IdentityUserId",
                        column: x => x.IdentityUserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecoveryChallenges_LegacyIdentityMappings_LegacyIdentityMappingId",
                        column: x => x.LegacyIdentityMappingId,
                        principalSchema: "Cognantic",
                        principalTable: "LegacyIdentityMappings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Departments",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.Id);
                    table.UniqueConstraint("AK_Departments_OrganizationId_BranchId_Id", x => new { x.OrganizationId, x.BranchId, x.Id });
                    table.ForeignKey(
                        name: "FK_Departments_Branches_OrganizationId_BranchId",
                        columns: x => new { x.OrganizationId, x.BranchId },
                        principalSchema: "Cognantic",
                        principalTable: "Branches",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SecurityAuditEvents",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActorIdentityUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ResourceType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ResourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    ResourceVersion = table.Column<byte[]>(type: "varbinary(8)", maxLength: 8, nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecurityAuditEvents", x => x.Id);
                    table.CheckConstraint("CK_SecurityAuditEvent_Outcome", "[Outcome] IN (1, 2, 3)");
                    table.CheckConstraint("CK_SecurityAuditEvent_Scope", "[BranchId] IS NULL OR [OrganizationId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_SecurityAuditEvents_AspNetUsers_ActorIdentityUserId",
                        column: x => x.ActorIdentityUserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SecurityAuditEvents_Branches_OrganizationId_BranchId",
                        columns: x => new { x.OrganizationId, x.BranchId },
                        principalSchema: "Cognantic",
                        principalTable: "Branches",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SecurityAuditEvents_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "Cognantic",
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffRoleGrants",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdentityUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Role = table.Column<int>(type: "int", nullable: false),
                    EffectiveFromUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EffectiveToUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffRoleGrants", x => x.Id);
                    table.CheckConstraint("CK_StaffRoleGrant_Dates", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
                    table.CheckConstraint("CK_StaffRoleGrant_Scope", "([Role] = 1 AND [BranchId] IS NULL) OR ([Role] IN (2, 3, 4) AND [BranchId] IS NOT NULL) OR ([Role] = 5)");
                    table.ForeignKey(
                        name: "FK_StaffRoleGrants_AspNetUsers_IdentityUserId",
                        column: x => x.IdentityUserId,
                        principalSchema: "Cognantic",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffRoleGrants_Branches_OrganizationId_BranchId",
                        columns: x => new { x.OrganizationId, x.BranchId },
                        principalSchema: "Cognantic",
                        principalTable: "Branches",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffRoleGrants_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "Cognantic",
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicianAssignments",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClinicianProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveFromUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EffectiveToUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicianAssignments", x => x.Id);
                    table.CheckConstraint("CK_ClinicianAssignment_Dates", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
                    table.ForeignKey(
                        name: "FK_ClinicianAssignments_Branches_OrganizationId_BranchId",
                        columns: x => new { x.OrganizationId, x.BranchId },
                        principalSchema: "Cognantic",
                        principalTable: "Branches",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicianAssignments_ClinicianProfiles_OrganizationId_ClinicianProfileId",
                        columns: x => new { x.OrganizationId, x.ClinicianProfileId },
                        principalSchema: "Cognantic",
                        principalTable: "ClinicianProfiles",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicServices",
                schema: "Cognantic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicServices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClinicServices_Branches_OrganizationId_BranchId",
                        columns: x => new { x.OrganizationId, x.BranchId },
                        principalSchema: "Cognantic",
                        principalTable: "Branches",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicServices_Departments_OrganizationId_BranchId_DepartmentId",
                        columns: x => new { x.OrganizationId, x.BranchId, x.DepartmentId },
                        principalSchema: "Cognantic",
                        principalTable: "Departments",
                        principalColumns: new[] { "OrganizationId", "BranchId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                schema: "Cognantic",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                schema: "Cognantic",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                schema: "Cognantic",
                table: "AspNetUsers",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "Cognantic",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthSessions_IdentityUserId_RevokedAtUtc_ExpiresAtUtc",
                schema: "Cognantic",
                table: "AuthSessions",
                columns: new[] { "IdentityUserId", "RevokedAtUtc", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicianAssignments_OrganizationId_BranchId",
                schema: "Cognantic",
                table: "ClinicianAssignments",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicianAssignments_OrganizationId_ClinicianProfileId_BranchId",
                schema: "Cognantic",
                table: "ClinicianAssignments",
                columns: new[] { "OrganizationId", "ClinicianProfileId", "BranchId" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicianProfiles_IdentityUserId",
                schema: "Cognantic",
                table: "ClinicianProfiles",
                column: "IdentityUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicianProfiles_OrganizationId_IdentityUserId",
                schema: "Cognantic",
                table: "ClinicianProfiles",
                columns: new[] { "OrganizationId", "IdentityUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicPatientIdentities_IdentityUserId",
                schema: "Cognantic",
                table: "ClinicPatientIdentities",
                column: "IdentityUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicPatientIdentities_LegacyPatientId",
                schema: "Cognantic",
                table: "ClinicPatientIdentities",
                column: "LegacyPatientId",
                unique: true,
                filter: "[LegacyPatientId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicPatientIdentities_OrganizationId_IdentityUserId",
                schema: "Cognantic",
                table: "ClinicPatientIdentities",
                columns: new[] { "OrganizationId", "IdentityUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicServices_OrganizationId_BranchId_DepartmentId",
                schema: "Cognantic",
                table: "ClinicServices",
                columns: new[] { "OrganizationId", "BranchId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyIdentityMappings_IdentityUserId",
                schema: "Cognantic",
                table: "LegacyIdentityMappings",
                column: "IdentityUserId",
                unique: true,
                filter: "[IdentityUserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyIdentityMappings_LegacyUserId",
                schema: "Cognantic",
                table: "LegacyIdentityMappings",
                column: "LegacyUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyIdentityMappings_LegacyUserId_LegacyClinicianId",
                schema: "Cognantic",
                table: "LegacyIdentityMappings",
                columns: new[] { "LegacyUserId", "LegacyClinicianId" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyIdentityMappings_LegacyUserId_LegacyPatientId",
                schema: "Cognantic",
                table: "LegacyIdentityMappings",
                columns: new[] { "LegacyUserId", "LegacyPatientId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryChallenges_IdentityUserId_Purpose",
                schema: "Cognantic",
                table: "RecoveryChallenges",
                columns: new[] { "IdentityUserId", "Purpose" });

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryChallenges_LegacyIdentityMappingId",
                schema: "Cognantic",
                table: "RecoveryChallenges",
                column: "LegacyIdentityMappingId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityAuditEvents_ActorIdentityUserId",
                schema: "Cognantic",
                table: "SecurityAuditEvents",
                column: "ActorIdentityUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityAuditEvents_OccurredAtUtc",
                schema: "Cognantic",
                table: "SecurityAuditEvents",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityAuditEvents_OrganizationId_BranchId",
                schema: "Cognantic",
                table: "SecurityAuditEvents",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffRoleGrants_IdentityUserId_OrganizationId_BranchId_Role",
                schema: "Cognantic",
                table: "StaffRoleGrants",
                columns: new[] { "IdentityUserId", "OrganizationId", "BranchId", "Role" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_StaffRoleGrants_OrganizationId_BranchId",
                schema: "Cognantic",
                table: "StaffRoleGrants",
                columns: new[] { "OrganizationId", "BranchId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetUserClaims",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "AuthSessions",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "ClinicianAssignments",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "ClinicPatientIdentities",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "ClinicServices",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "RecoveryChallenges",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "SecurityAuditEvents",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "StaffRoleGrants",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "ClinicianProfiles",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "Departments",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "LegacyIdentityMappings",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "Branches",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "AspNetUsers",
                schema: "Cognantic");

            migrationBuilder.DropTable(
                name: "Organizations",
                schema: "Cognantic");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Patients_UserId_Id",
                schema: "Cognantic",
                table: "Patients");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Clinician_UserId_Id",
                schema: "Cognantic",
                table: "Clinician");
        }
    }
}
