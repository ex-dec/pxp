using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProxmoxProvisioner.API.Migrations
{
    /// <inheritdoc />
    public partial class AddBackupJobStorageMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "backupjob_storageobjectkey",
                table: "dbs000_backupjob",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "backupjob_storageprovider",
                table: "dbs000_backupjob",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "backupjob_storageobjectkey",
                table: "dbs000_backupjob");

            migrationBuilder.DropColumn(
                name: "backupjob_storageprovider",
                table: "dbs000_backupjob");
        }
    }
}
