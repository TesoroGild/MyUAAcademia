using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Repository
{
    public class EmployeeRepository : IEmployeeInterface
    {
        private readonly DataContext _context;
        public EmployeeRepository(DataContext context)
        {
            _context = context;
        }

        public bool EmployeeExists(string code)
        {
            return _context.Employees.Any(e => e.Code == code);
        }

        public bool EmployeeExistsV1(string code, string email)
        {
            return _context.Employees.Any(e => e.Code == code && e.PersonalEmail == email);
        }

        /*CREATE*/
        public Employees CreateEmployee(Employees employees)
        {
            _context.Add(employees);
            _context.SaveChanges();
            return employees;
        }

        public EmployeesContracts CreateUserContract(EmployeesContracts employeeContract)
        {
            _context.EmployeesContracts.Add(employeeContract);
            _context.SaveChanges();
            return employeeContract;
        }


        /*READ*/
        public ICollection<EmployeesContracts> GetAssignments(string? empCode)
        {
            return _context.EmployeesContracts
                .Include(ec => ec.Employee)
                .Include(ec => ec.Contract)
                .Where(ec => empCode == null || ec.EmpCode == empCode)
                .OrderBy(ec => ec.EmpCode).ThenByDescending(ec => ec.RealStartingDate)
                .ToList();
        }

        public EmployeesContracts? GetAssignment(string empCode, string contractCode)
        {
            return _context.EmployeesContracts
                .Include(ec => ec.Employee)
                .Include(ec => ec.Contract)
                .FirstOrDefault(ec => ec.EmpCode == empCode && ec.ContractCode == contractCode);
        }

        public void UpdateRole(string code, UserRole role)
        {
            var employee = _context.Employees.FirstOrDefault(e => e.Code == code);
            if (employee == null) return;
            employee.UserRole = role;
            _context.SaveChanges();
        }

        public EmployeesContracts UpdateAssignment(EmployeesContracts assignment)
        {
            _context.SaveChanges();
            return assignment;
        }

        public Employees GetEmployee(string code)
        {
            return _context.Employees.Where(e => e.Code.ToUpper() == code.ToUpper())
                .FirstOrDefault();
        }

        public ICollection<Employees> GetEmployees()
        {
            return _context.Employees
                .OrderBy(u => u.LastName)
                .ToList();
        }

        public Employees GetEmployeeForReset(ResetCredentialsDto resetCredentials)
        {
            return _context.Employees.SingleOrDefault(e => e.Code == resetCredentials.Code && e.PersonalEmail == resetCredentials.Email);
        }



        /*UPDATE*/
        public async Task<int> UpdatePasswordAsync(ResetPasswordCredentials resetPasswordCredentials)
        {
            var employee = await _context.Employees
                .FirstOrDefaultAsync(u => u.Code == resetPasswordCredentials.UserCode);

            if (employee == null)
                return 0; // utilisateur introuvable

            employee.Pwd = resetPasswordCredentials.NewPwd;
            //employee.UpdatedAt = DateTime.UtcNow;

            return await _context.SaveChangesAsync();
        }

        public Employees UpdateEmployee(EmployeeTU eltsToUpdate)
        {
            var employee = GetEmployee(eltsToUpdate.Code);

            if (employee != null)
            {
                if (!string.IsNullOrWhiteSpace(eltsToUpdate.PhoneNumber))
                {
                    employee.PhoneNumber = eltsToUpdate.PhoneNumber;
                }
                if (!string.IsNullOrWhiteSpace(eltsToUpdate.FirstName))
                {
                    employee.FirstName = eltsToUpdate.FirstName;
                }
                if (!string.IsNullOrWhiteSpace(eltsToUpdate.LastName))
                {
                    employee.LastName = eltsToUpdate.LastName;
                }
                if (!string.IsNullOrWhiteSpace(eltsToUpdate.StreetAddress)) employee.StreetAddress = eltsToUpdate.StreetAddress.Trim();
                if (!string.IsNullOrWhiteSpace(eltsToUpdate.PersonalEmail)) employee.PersonalEmail = eltsToUpdate.PersonalEmail.Trim();
                if (!string.IsNullOrWhiteSpace(eltsToUpdate.Nationality)) employee.Nationality = eltsToUpdate.Nationality.Trim();
                if (eltsToUpdate.Nas.HasValue) employee.Nas = eltsToUpdate.Nas.Value;
                if (eltsToUpdate.BirthDay.HasValue) employee.BirthDay = eltsToUpdate.BirthDay.Value;
                if (eltsToUpdate.Sexe.HasValue) employee.Sexe = eltsToUpdate.Sexe.Value;
                if (eltsToUpdate.LegalStatus.HasValue) employee.LegalStatus = eltsToUpdate.LegalStatus.Value;
                if (eltsToUpdate.NewProfessionalEmail != null) employee.ProfessionalEmail = eltsToUpdate.NewProfessionalEmail;

                _context.Employees.Update(employee);
                _context.SaveChanges();
            }
            return employee;
        }

        public void SetSuspended(string code, bool isSuspended)
        {
            var employee = _context.Employees.FirstOrDefault(e => e.Code == code);
            if (employee == null) return;
            employee.IsSuspended = isSuspended;
            _context.SaveChanges();
        }

        /*DELETE*/
    }
}
