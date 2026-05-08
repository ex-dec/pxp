using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProxmoxProvisioner.API.Migrations
{
    /// <inheritdoc />
    public partial class UpdateProxmoxVmidUniqueIndexFilter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_dbs000_pveserver_pveserver_proxmoxvmid",
                table: "dbs000_pveserver");

            migrationBuilder.CreateIndex(
                name: "IX_dbs000_pveserver_pveserver_proxmoxvmid",
                table: "dbs000_pveserver",
                column: "pveserver_proxmoxvmid",
                unique: true,
                filter: "pveserver_isactive = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_dbs000_pveserver_pveserver_proxmoxvmid",
                table: "dbs000_pveserver");

            migrationBuilder.CreateIndex(
                name: "IX_dbs000_pveserver_pveserver_proxmoxvmid",
                table: "dbs000_pveserver",
                column: "pveserver_proxmoxvmid",
                unique: true);
        }
    }
}
