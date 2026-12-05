using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PeKeyMngr.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixUserRoleManyToMany : Migration
    {
        /// <inheritdoc />
        // 1:N kapcsolat N:M-re
        // egy szerepkor tobb felhasznalohoz is hozzarendelheto
        // ideiglenes tablak= adatmegorzes (felhasznalok kulcsjogosultsagok)
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.Sql("""
                CREATE TEMP TABLE UserRoleBackup AS
                    SELECT ApplicationUserId AS UserId, RoleId
                    FROM CustomRoles WHERE ApplicationUserId IS NOT NULL;

                CREATE TEMP TABLE KeyRoleBackup AS
                    SELECT KeyId, RequiredRolesRoleId FROM KeyRole;
                """);

            migrationBuilder.CreateTable(
                name: "CustomRolesNew",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RoleName = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomRoles", x => x.RoleId);
                });

            migrationBuilder.Sql("""
                INSERT INTO CustomRolesNew (RoleId, RoleName)
                    SELECT RoleId, RoleName FROM CustomRoles;
                """);

 
            migrationBuilder.DropTable(
                name: "KeyRole");

            migrationBuilder.DropTable(
                name: "CustomRoles");

            migrationBuilder.RenameTable(
                name: "CustomRolesNew",
                newName: "CustomRoles");

            migrationBuilder.CreateTable(
                name: "KeyRole",
                columns: table => new
                {
                    KeyId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RequiredRolesRoleId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KeyRole", x => new { x.KeyId, x.RequiredRolesRoleId });
                    table.ForeignKey(
                        name: "FK_KeyRole_CustomRoles_RequiredRolesRoleId",
                        column: x => x.RequiredRolesRoleId,
                        principalTable: "CustomRoles",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KeyRole_Keys_KeyId",
                        column: x => x.KeyId,
                        principalTable: "Keys",
                        principalColumn: "KeyId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KeyRole_RequiredRolesRoleId",
                table: "KeyRole",
                column: "RequiredRolesRoleId");

            migrationBuilder.Sql("""
                INSERT INTO KeyRole (KeyId, RequiredRolesRoleId)
                    SELECT KeyId, RequiredRolesRoleId FROM KeyRoleBackup;
                """);

            migrationBuilder.CreateTable(
                name: "UserRole",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    RoleId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRole", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRole_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserRole_CustomRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "CustomRoles",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_RoleId",
                table: "UserRole",
                column: "RoleId");

            migrationBuilder.Sql("""
                INSERT INTO UserRole (UserId, RoleId)
                    SELECT UserId, RoleId FROM UserRoleBackup;
                """);

            migrationBuilder.Sql("""
                CREATE TEMP TABLE IntegrityCheck (Valid INTEGER NOT NULL CHECK (Valid = 1));
                INSERT INTO IntegrityCheck VALUES (
                    (SELECT COUNT(*) FROM UserRole) = (SELECT COUNT(*) FROM UserRoleBackup)
                    AND (SELECT COUNT(*) FROM KeyRole) = (SELECT COUNT(*) FROM KeyRoleBackup)
                    AND NOT EXISTS (SELECT 1 FROM pragma_foreign_key_check('UserRole'))
                    AND NOT EXISTS (SELECT 1 FROM pragma_foreign_key_check('KeyRole'))
                );
                DROP TABLE IntegrityCheck;
                DROP TABLE UserRoleBackup;
                DROP TABLE KeyRoleBackup;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TEMP TABLE RollbackCheck (
                    Valid INTEGER NOT NULL CONSTRAINT CannotCollapseSharedRoles CHECK (Valid = 1)
                );
                INSERT INTO RollbackCheck VALUES (
                    NOT EXISTS (SELECT RoleId FROM UserRole GROUP BY RoleId HAVING COUNT(*) > 1)
                    AND NOT EXISTS (SELECT 1 FROM pragma_foreign_key_check('UserRole'))
                );
                DROP TABLE RollbackCheck;
                """);

            migrationBuilder.Sql("""
                CREATE TEMP TABLE KeyRoleBackup AS
                    SELECT KeyId, RequiredRolesRoleId FROM KeyRole;
                """);

            migrationBuilder.CreateTable(
                name: "CustomRolesOld",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RoleName = table.Column<string>(type: "TEXT", nullable: false),
                    ApplicationUserId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomRoles", x => x.RoleId);
                    table.ForeignKey(
                        name: "FK_CustomRoles_AspNetUsers_ApplicationUserId",
                        column: x => x.ApplicationUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.Sql("""
                INSERT INTO CustomRolesOld (RoleId, RoleName, ApplicationUserId)
                    SELECT r.RoleId, r.RoleName, ur.UserId
                    FROM CustomRoles AS r LEFT JOIN UserRole AS ur ON ur.RoleId = r.RoleId;
                """);

            migrationBuilder.DropTable(
                name: "UserRole");

            migrationBuilder.DropTable(
                name: "KeyRole");

            migrationBuilder.DropTable(
                name: "CustomRoles");

            migrationBuilder.RenameTable(
                name: "CustomRolesOld",
                newName: "CustomRoles");

            migrationBuilder.CreateIndex(
                name: "IX_CustomRoles_ApplicationUserId",
                table: "CustomRoles",
                column: "ApplicationUserId");

            migrationBuilder.CreateTable(
                name: "KeyRole",
                columns: table => new
                {
                    KeyId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RequiredRolesRoleId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KeyRole", x => new { x.KeyId, x.RequiredRolesRoleId });
                    table.ForeignKey(
                        name: "FK_KeyRole_CustomRoles_RequiredRolesRoleId",
                        column: x => x.RequiredRolesRoleId,
                        principalTable: "CustomRoles",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KeyRole_Keys_KeyId",
                        column: x => x.KeyId,
                        principalTable: "Keys",
                        principalColumn: "KeyId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KeyRole_RequiredRolesRoleId",
                table: "KeyRole",
                column: "RequiredRolesRoleId");

            migrationBuilder.Sql("""
                INSERT INTO KeyRole (KeyId, RequiredRolesRoleId)
                    SELECT KeyId, RequiredRolesRoleId FROM KeyRoleBackup;
                """);

            migrationBuilder.Sql("""
                CREATE TEMP TABLE IntegrityCheck (Valid INTEGER NOT NULL CHECK (Valid = 1));
                INSERT INTO IntegrityCheck VALUES (
                    (SELECT COUNT(*) FROM KeyRole) = (SELECT COUNT(*) FROM KeyRoleBackup)
                    AND NOT EXISTS (SELECT 1 FROM pragma_foreign_key_check('CustomRoles'))
                    AND NOT EXISTS (SELECT 1 FROM pragma_foreign_key_check('KeyRole'))
                );
                DROP TABLE IntegrityCheck;
                DROP TABLE KeyRoleBackup;
                """);
        }
    }
}
