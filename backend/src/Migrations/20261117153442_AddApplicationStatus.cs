using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyUAAcademiaB.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicationStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "applied_at",
                table: "user_program_enrollments",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<string>(
                name: "refusal_reason",
                table: "user_program_enrollments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "responded_at",
                table: "user_program_enrollments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "reviewed_at",
                table: "user_program_enrollments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "reviewed_by_code",
                table: "user_program_enrollments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "user_program_enrollments",
                type: "text",
                nullable: false,
                defaultValue: "Pending");

            migrationBuilder.AddCheckConstraint(
                name: "ck_enrollment_response_after_review",
                table: "user_program_enrollments",
                sql: "responded_at IS NULL OR reviewed_at IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_enrollment_review_pair",
                table: "user_program_enrollments",
                sql: "(reviewed_at IS NULL) = (reviewed_by_code IS NULL)");

            migrationBuilder.Sql("UPDATE user_program_enrollments SET status = 'Enrolled' WHERE is_enrolled = true;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_enrollment_response_after_review",
                table: "user_program_enrollments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_enrollment_review_pair",
                table: "user_program_enrollments");

            migrationBuilder.DropColumn(
                name: "applied_at",
                table: "user_program_enrollments");

            migrationBuilder.DropColumn(
                name: "refusal_reason",
                table: "user_program_enrollments");

            migrationBuilder.DropColumn(
                name: "responded_at",
                table: "user_program_enrollments");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                table: "user_program_enrollments");

            migrationBuilder.DropColumn(
                name: "reviewed_by_code",
                table: "user_program_enrollments");

            migrationBuilder.DropColumn(
                name: "status",
                table: "user_program_enrollments");
        }
    }
}
