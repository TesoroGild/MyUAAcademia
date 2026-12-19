using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IEmployeeInterface
    {
        bool EmployeeExists(string code);

        // Création d'employé : l'employé et son contrat initial, tout ou rien
        Task<IDbContextTransaction> BeginTransactionAsync();

        /*CREATE*/
        Employees CreateEmployee(Employees employees);
        EmployeesContracts CreateUserContract(EmployeesContracts employeeContract);
        // Attributions (avec l'employé et le poste) : toutes, ou celles d'un employé
        ICollection<EmployeesContracts> GetAssignments(string? empCode);
        EmployeesContracts? GetAssignment(string empCode, string contractCode);
        EmployeesContracts UpdateAssignment(EmployeesContracts assignment);
        void UpdateRole(string code, UserRole role);

        /*READ*/
        Employees GetEmployee(string code);
        ICollection<Employees> GetEmployees();
        Employees GetEmployeeForReset(ResetCredentialsDto resetCredentials);

        /*UPDATE*/
        Task<int> UpdatePasswordAsync(ResetPasswordCredentials resetPasswordCredentials);
        Employees UpdateEmployee(EmployeeTU eltsToUpdate);
        void SetSuspended(string code, bool isSuspended);

        /*DELETE*/
    }
}
