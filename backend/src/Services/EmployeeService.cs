using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Text;

namespace MyUAAcademiaB.Services
{
    public class EmployeeService(IEmployeeInterface employeeInterface, IContractInterface contractInterface,
        ISessionCalendar sessionCalendar) : IEmployeeService
    {
        public const string ContractOverlap = "CONTRACT_OVERLAP";
        public const string ContractAlreadyAssigned = "CONTRACT_ALREADY_ASSIGNED";

        // ── Attributions ─────────────────────────────────────────────────────

        public ICollection<AssignmentDto> GetAssignments(string? empCode)
        {
            var today = sessionCalendar.Today();
            return (employeeInterface.GetAssignments(empCode) ?? [])
                .Select(a => ToDto(a, a.Employee, a.Contract, today))
                .ToList();
        }

        public AssignmentResult AssignContract(string empCode, AssignContractDto dto, string callerCode)
        {
            var employee = employeeInterface.GetEmployee(empCode);
            if (employee == null) return Fail(ReviewOutcome.NotFound, "Employé introuvable.");

            var contract = contractInterface.GetContract(dto.ContractCode);
            if (contract == null) return Fail(ReviewOutcome.NotFound, "Poste introuvable.");

            return AssignContract(employee, contract, dto, callerCode);
        }

        // Aussi utilisée par la création d'employé pour son contrat initial
        public AssignmentResult AssignContract(Employees employee, Contracts contract, AssignContractDto dto, string callerCode)
        {
            if (employee.UserRole == UserRole.Admin)
                return Fail(ReviewOutcome.Forbidden, "Le compte admin est institutionnel : il ne reçoit pas de contrat.", ForbiddenCodes.ForbiddenRole);

            var dateError = EmploymentRules.CheckDates(dto.RealStartingDate, dto.RealEndDate);
            if (dateError != null) return Fail(ReviewOutcome.BadRequest, dateError);

            var existing = employeeInterface.GetAssignments(employee.Code) ?? [];

            // La clé (employé, poste) interdit le même poste deux fois : un renouvellement passe par un nouveau poste
            if (existing.Any(a => a.ContractCode == contract.Code))
                return Fail(ReviewOutcome.Conflict, "Ce poste est déjà attribué à cette personne.", ContractAlreadyAssigned);

            var overlap = existing.FirstOrDefault(a =>
                EmploymentRules.Overlaps(a.RealStartingDate, a.RealEndDate, dto.RealStartingDate, dto.RealEndDate));
            if (overlap != null)
                return Fail(ReviewOutcome.Conflict,
                    $"Ce contrat chevauche le contrat {overlap.ContractCode} ({EmploymentRules.Period(overlap.RealStartingDate, overlap.RealEndDate)}).",
                    ContractOverlap);

            var assignment = new EmployeesContracts
            {
                EmpCode = employee.Code!,
                ContractCode = contract.Code,
                RealStartingDate = dto.RealStartingDate,
                RealEndDate = dto.RealEndDate,
                RealSalary = dto.RealSalary,
                AssignedAt = DateTime.UtcNow,
                AssignedByCode = callerCode
            };
            // Le rôle de la personne ne change pas ici : il est recalculé à la connexion (§7)
            var created = employeeInterface.CreateUserContract(assignment)
                ?? throw new InvalidOperationException("L'attribution n'a pas pu être enregistrée.");

            return new(new ReviewResult(ReviewOutcome.Ok), ToDto(created, employee, contract, sessionCalendar.Today()));
        }

        // Fin anticipée : on raccourcit (jamais prolonger ici) ; une date passée est permise (départ saisi après coup)
        public AssignmentResult EndContract(string empCode, string contractCode, EndContractDto dto)
        {
            var assignment = employeeInterface.GetAssignment(empCode, contractCode);
            if (assignment == null) return Fail(ReviewOutcome.NotFound, "Attribution introuvable.");

            if (dto.RealEndDate < assignment.RealStartingDate)
                return Fail(ReviewOutcome.BadRequest, "La date de fin doit être postérieure ou égale à la date de début.");

            if (assignment.RealEndDate.HasValue && dto.RealEndDate > assignment.RealEndDate.Value)
                return Fail(ReviewOutcome.BadRequest, "Une fin anticipée raccourcit le contrat : la nouvelle date ne peut pas dépasser la fin prévue.");

            assignment.RealEndDate = dto.RealEndDate;
            employeeInterface.UpdateAssignment(assignment);

            return new(new ReviewResult(ReviewOutcome.Ok),
                ToDto(assignment, assignment.Employee, assignment.Contract, sessionCalendar.Today()));
        }

        // ── Accès à la connexion ───────────────────────────────────────────────

        // À appeler après la vérification du mot de passe : l'état du compte n'est jamais révélé avant.
        // Le rôle vient du contrat en cours ; Employees.UserRole en garde une copie, mise à jour si elle a changé.
        public EmployeeAccess CheckAccess(Employees employee)
        {
            if (employee.IsSuspended)
                return new(ForbiddenCodes.AccountSuspended, "Votre compte est suspendu. Contactez l'administration.", employee.UserRole);

            if (employee.UserRole == UserRole.Admin)
                return new(null, null, UserRole.Admin);   // compte institutionnel, exempté de contrat

            var current = EmploymentRules.CurrentAssignment(employeeInterface.GetAssignments(employee.Code) ?? [], sessionCalendar.Today());
            if (current == null)
                return new(ForbiddenCodes.NoActiveContract, "Vous n'avez aucun contrat en cours. Contactez l'administration.", employee.UserRole);

            var role = current.Contract?.GrantedRole ?? employee.UserRole;
            if (role != employee.UserRole)
            {
                employee.UserRole = role;
                employeeInterface.UpdateRole(employee.Code!, role);
            }
            return new(null, null, role);
        }

        private static AssignmentResult Fail(ReviewOutcome outcome, string message, string? code = null) =>
            new(new ReviewResult(outcome, message, code));

        private static AssignmentDto ToDto(EmployeesContracts a, Employees? employee, Contracts? contract, DateOnly today) => new()
        {
            EmpCode = a.EmpCode,
            FirstName = employee?.FirstName,
            LastName = employee?.LastName,
            ContractCode = a.ContractCode,
            JobTitle = contract?.JobTitle,
            Department = contract?.Department,
            GrantedRole = contract?.GrantedRole,
            RealStartingDate = a.RealStartingDate,
            RealEndDate = a.RealEndDate,
            RealSalary = a.RealSalary,
            AssignedAt = a.AssignedAt,
            AssignedByCode = a.AssignedByCode,
            Status = EmploymentRules.Status(a.RealStartingDate, a.RealEndDate, today)
        };

        // ── Code employé ─────────────────────────────────────────────────────

        public string GenerateCode(string lastName, string firstName, DateOnly birthDay, char sexe, UserRole job, DateOnly startingDate)
        {
            //Diamond DM, Gold GD, Silver SV, Copper CP.
            var code = new StringBuilder();
            code.Append(lastName.Substring(0, 3).ToUpper());
            code.Append(firstName.Substring(0, 1).ToUpper());

            int day = birthDay.Day;
            int month = birthDay.Month;
            int year = birthDay.Year;

            if (year >= 2000) day += 62;

            if (sexe.Equals('F')) month += 33;
            else if (sexe.Equals('M')) month += 12;
            else if (sexe.Equals('O')) month += 5;
            else if (sexe.Equals('-')) month += 71;

            code.Append(day.ToString("D2"));
            code.Append(month.ToString("D2"));
            code.Append(year.ToString("D4"));

            if (job.Equals(UserRole.Director)) code.Append("DG");
            else if (job.Equals(UserRole.Admin)) code.Append("AD");
            else if (job.Equals(UserRole.Professor)) code.Append("PF");
            else if (job.Equals(UserRole.Cashier)) code.Append("CS");
            else if (job == UserRole.Secretary) code.Append("SC");

                code.Append(DateTime.Today.Year - startingDate.Year);

            return code.ToString();
        }
    }
}
