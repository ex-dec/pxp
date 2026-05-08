using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProxmoxProvisioner.API.Migrations
{
    /// <inheritdoc />
    public partial class AddWgClientEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "dbs000_wg_client",
                columns: table => new
                {
                    wgclient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    wgclient_wgid = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    wgclient_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    wgclient_ownerid = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    wgclient_createdat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    wgclient_isactive = table.Column<bool>(type: "boolean", nullable: false),
                    wgclient_deleteddate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dbs000_wg_client", x => x.wgclient_id);
                    table.ForeignKey(
                        name: "FK_dbs000_wg_client_dbs000_user_wgclient_ownerid",
                        column: x => x.wgclient_ownerid,
                        principalTable: "dbs000_user",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_dbs000_wg_client_wgclient_isactive_wgclient_ownerid",
                table: "dbs000_wg_client",
                columns: new[] { "wgclient_isactive", "wgclient_ownerid" });

            migrationBuilder.CreateIndex(
                name: "IX_dbs000_wg_client_wgclient_wgid",
                table: "dbs000_wg_client",
                column: "wgclient_wgid",
                unique: true,
                filter: "wgclient_isactive = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dbs000_wg_client");
        }
    }
}
