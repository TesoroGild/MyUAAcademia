using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyUAAcademiaB.Migrations
{
    /// <inheritdoc />
    public partial class EditStatusName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "user_status",
                table: "users");

            migrationBuilder.DropColumn(
                name: "user_status",
                table: "employees");

            migrationBuilder.RenameColumn(
                name: "emp_status",
                table: "employees",
                newName: "legal_status");

            migrationBuilder.AddColumn<string>(
                name: "legal_status",
                table: "users",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "legal_status",
                table: "users");

            migrationBuilder.RenameColumn(
                name: "legal_status",
                table: "employees",
                newName: "emp_status");

            migrationBuilder.AddColumn<string>(
                name: "user_status",
                table: "users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "user_status",
                table: "employees",
                type: "text",
                nullable: true);
        }
    }
}
