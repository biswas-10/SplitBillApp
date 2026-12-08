using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SplitBill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOptionalUserPhone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_member_accounts_GroupId",
                table: "member_accounts");

            migrationBuilder.RenameColumn(
                name: "IsCurrentUser",
                table: "member_accounts",
                newName: "IsCreator");

            migrationBuilder.AddColumn<string>(
                name: "InvitationStatus",
                table: "member_accounts",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "member_accounts",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "Username",
                table: "member_accounts",
                type: "character varying(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "journal_entries",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "CreatedByUsername",
                table: "journal_entries",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "ReversedByUserId",
                table: "journal_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReversedByUsername",
                table: "journal_entries",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "expense_groups",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "user_accounts",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Username = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    PhoneCountryCode = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: true),
                    PhoneNumber = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_accounts", x => x.UserId);
                });

            migrationBuilder.CreateIndex(
                name: "ix_member_accounts_user_invitation",
                table: "member_accounts",
                columns: new[] { "UserId", "InvitationStatus" });

            migrationBuilder.CreateIndex(
                name: "ux_member_accounts_group_user",
                table: "member_accounts",
                columns: new[] { "GroupId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_user_accounts_phone",
                table: "user_accounts",
                columns: new[] { "PhoneCountryCode", "PhoneNumber" },
                unique: true,
                filter: "\"PhoneCountryCode\" IS NOT NULL AND \"PhoneNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_user_accounts_username",
                table: "user_accounts",
                column: "Username",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_member_accounts_user_accounts_UserId",
                table: "member_accounts",
                column: "UserId",
                principalTable: "user_accounts",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_member_accounts_user_accounts_UserId",
                table: "member_accounts");

            migrationBuilder.DropTable(
                name: "user_accounts");

            migrationBuilder.DropIndex(
                name: "ix_member_accounts_user_invitation",
                table: "member_accounts");

            migrationBuilder.DropIndex(
                name: "ux_member_accounts_group_user",
                table: "member_accounts");

            migrationBuilder.DropColumn(
                name: "InvitationStatus",
                table: "member_accounts");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "member_accounts");

            migrationBuilder.DropColumn(
                name: "Username",
                table: "member_accounts");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "journal_entries");

            migrationBuilder.DropColumn(
                name: "CreatedByUsername",
                table: "journal_entries");

            migrationBuilder.DropColumn(
                name: "ReversedByUserId",
                table: "journal_entries");

            migrationBuilder.DropColumn(
                name: "ReversedByUsername",
                table: "journal_entries");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "expense_groups");

            migrationBuilder.RenameColumn(
                name: "IsCreator",
                table: "member_accounts",
                newName: "IsCurrentUser");

            migrationBuilder.CreateIndex(
                name: "IX_member_accounts_GroupId",
                table: "member_accounts",
                column: "GroupId");
        }
    }
}
