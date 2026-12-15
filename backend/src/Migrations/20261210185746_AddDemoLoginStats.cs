using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyUAAcademiaB.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoLoginStats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "demo_login_dailies",
                columns: table => new
                {
                    day = table.Column<DateOnly>(type: "date", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_demo_login_dailies", x => new { x.day, x.role });
                });

            // THROWAWAY BRANCH: the column already exists, so this migration fails on an empty database
            migrationBuilder.Sql("ALTER TABLE demo_login_dailies ADD COLUMN count integer;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "demo_login_dailies");
        }
    }
}
