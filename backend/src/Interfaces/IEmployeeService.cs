using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IEmployeeService
    {
        string GenerateCode(string lastName, string firstName, DateOnly birthDay, char sexe, UserRole job, DateOnly startingDate);

        // Attributions de postes (spec « accès des employés », §8)
        ICollection<AssignmentDto> GetAssignments(string? empCode);
        AssignmentResult AssignContract(string empCode, AssignContractDto dto, string callerCode);
        AssignmentResult AssignContract(Employees employee, Contracts contract, AssignContractDto dto, string callerCode);
        AssignmentResult EndContract(string empCode, string contractCode, EndContractDto dto);

        // Règle d'accès et rôle à la connexion, à la reconnexion et à la connexion démo (§2 et §7)
        EmployeeAccess CheckAccess(Employees employee);
    }
}
