using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyUAAcademiaB.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceValidationWithSuspension : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Employés : suspension et date de création (tous actifs : on ne recopie pas is_validated, sens inversé)
            migrationBuilder.DropColumn(name: "is_validated", table: "employees");
            migrationBuilder.AddColumn<bool>(name: "is_suspended", table: "employees", type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<DateTime>(name: "created_at", table: "employees", type: "timestamp with time zone", nullable: true);

            // 2. Attributions : « terminé » se déduit de real_end_date
            migrationBuilder.DropIndex(name: "ix_employees_contracts_emp_code", table: "employees_contracts");
            migrationBuilder.DropColumn(name: "is_contract_over", table: "employees_contracts");
            migrationBuilder.AddColumn<DateTime>(name: "assigned_at", table: "employees_contracts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<string>(name: "assigned_by_code", table: "employees_contracts", type: "text", nullable: true);

            // 3. Remplissage des lignes existantes (cette migration seulement)
            migrationBuilder.Sql(@"
                UPDATE employees_contracts
                SET assigned_at = (real_starting_date - INTERVAL '1 month')::timestamp AT TIME ZONE 'America/Toronto',
                    assigned_by_code = COALESCE(
                        (SELECT code FROM employees WHERE lower(code) = 'emp1'),
                        (SELECT code FROM employees WHERE user_role = 'Admin' AND is_demo = false ORDER BY code LIMIT 1),
                        (SELECT code FROM employees WHERE user_role = 'Admin' ORDER BY code LIMIT 1));

                UPDATE employees e
                SET created_at = COALESCE(
                    (SELECT (MIN(ec.real_starting_date) - INTERVAL '1 month')::timestamp AT TIME ZONE 'America/Toronto'
                     FROM employees_contracts ec WHERE ec.emp_code = e.code),
                    now());");

            // 4. Colonnes obligatoires une fois remplies, puis la clé étrangère
            migrationBuilder.AlterColumn<DateTime>(name: "created_at", table: "employees", type: "timestamp with time zone", nullable: false,
                oldClrType: typeof(DateTime), oldType: "timestamp with time zone", oldNullable: true);
            migrationBuilder.AlterColumn<DateTime>(name: "assigned_at", table: "employees_contracts", type: "timestamp with time zone", nullable: false,
                oldClrType: typeof(DateTime), oldType: "timestamp with time zone", oldNullable: true);
            migrationBuilder.AlterColumn<string>(name: "assigned_by_code", table: "employees_contracts", type: "text", nullable: false,
                oldClrType: typeof(string), oldType: "text", oldNullable: true);

            migrationBuilder.CreateIndex(name: "ix_employees_contracts_assigned_by_code", table: "employees_contracts", column: "assigned_by_code");
            migrationBuilder.AddForeignKey(name: "fk_employees_contracts_employees_assigned_by_code", table: "employees_contracts",
                column: "assigned_by_code", principalTable: "employees", principalColumn: "code", onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "fk_employees_contracts_employees_assigned_by_code", table: "employees_contracts");
            migrationBuilder.DropIndex(name: "ix_employees_contracts_assigned_by_code", table: "employees_contracts");
            migrationBuilder.DropColumn(name: "assigned_at", table: "employees_contracts");
            migrationBuilder.DropColumn(name: "assigned_by_code", table: "employees_contracts");
            migrationBuilder.AddColumn<bool>(name: "is_contract_over", table: "employees_contracts", type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.CreateIndex(name: "ix_employees_contracts_emp_code", table: "employees_contracts", column: "emp_code",
                unique: true, filter: "\"is_contract_over\" = false");

            migrationBuilder.DropColumn(name: "is_suspended", table: "employees");
            migrationBuilder.DropColumn(name: "created_at", table: "employees");
            migrationBuilder.AddColumn<bool>(name: "is_validated", table: "employees", type: "boolean", nullable: false, defaultValue: true);
        }
    }
}
