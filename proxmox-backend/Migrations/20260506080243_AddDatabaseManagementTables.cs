using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProxmoxProvisioner.API.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseManagementTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "dbs000_backupjob",
                columns: table => new
                {
                    backupjob_id = table.Column<Guid>(type: "uuid", nullable: false),
                    backupjob_databasename = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    backupjob_status = table.Column<int>(type: "integer", nullable: false),
                    backupjob_filepath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    backupjob_filesizebytes = table.Column<long>(type: "bigint", nullable: true),
                    backupjob_errormessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    backupjob_createddate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    backupjob_completeddate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    backupjob_createdby = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dbs000_backupjob", x => x.backupjob_id);
                });

            migrationBuilder.CreateTable(
                name: "dbs000_database",
                columns: table => new
                {
                    database_id = table.Column<Guid>(type: "uuid", nullable: false),
                    database_name = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    database_description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    database_encoding = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    database_ownerid = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    database_isactive = table.Column<bool>(type: "boolean", nullable: false),
                    database_createddate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    database_updateddate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    database_deleteddate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    database_createdby = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    database_updatedby = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    database_deletedby = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dbs000_database", x => x.database_id);
                    table.ForeignKey(
                        name: "FK_dbs000_database_dbs000_user_database_ownerid",
                        column: x => x.database_ownerid,
                        principalTable: "dbs000_user",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_dbs000_backupjob_backupjob_databasename_backupjob_status",
                table: "dbs000_backupjob",
                columns: new[] { "backupjob_databasename", "backupjob_status" });

            migrationBuilder.CreateIndex(
                name: "IX_dbs000_database_database_isactive_database_name",
                table: "dbs000_database",
                columns: new[] { "database_isactive", "database_name" });

            migrationBuilder.CreateIndex(
                name: "IX_dbs000_database_database_isactive_database_ownerid",
                table: "dbs000_database",
                columns: new[] { "database_isactive", "database_ownerid" });

            migrationBuilder.CreateIndex(
                name: "IX_dbs000_database_database_ownerid",
                table: "dbs000_database",
                column: "database_ownerid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dbs000_backupjob");

            migrationBuilder.DropTable(
                name: "dbs000_database");
        }
    }
}
