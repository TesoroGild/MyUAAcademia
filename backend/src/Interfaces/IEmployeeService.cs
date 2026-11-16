using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Interfaces
{
    public interface IEmployeeService
    {
        string GenerateCode(string lastName, string firstName, DateOnly birthDay, char sexe, UserRole job, DateOnly startingDate);
    }
}
