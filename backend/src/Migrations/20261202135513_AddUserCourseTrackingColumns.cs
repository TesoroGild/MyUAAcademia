using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyUAAcademiaB.Migrations
{
    /// <inheritdoc />
    public partial class AddUserCourseTrackingColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "enrolled_at",
                table: "user_courses",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "enrolled_by_code",
                table: "user_courses",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_late_registration",
                table: "user_courses",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "enrolled_at",
                table: "user_courses");

            migrationBuilder.DropColumn(
                name: "enrolled_by_code",
                table: "user_courses");

            migrationBuilder.DropColumn(
                name: "is_late_registration",
                table: "user_courses");
        }
    }
}
