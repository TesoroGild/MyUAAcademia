using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB
{
    public class Seed(DataContext dataContext, IAuthService authService, IConfiguration config)
    {
        private readonly DataContext _dataContext = dataContext;
        private readonly IAuthService _authService = authService;

        private const string DemoProgramTitle = "DEMO-INF";
        private static readonly (string Code, string FirstName)[] DemoApplicants =
        [
            ("DEMO-APP-001", "Alice"),
            ("DEMO-APP-002", "Bob")
        ];

        public void SeedDataContext()
        {
            // l'ordre compte : le programme référence l'admin, les candidatures référencent le programme
            SeedAdmin();
            SeedDirector();
            SeedProfessor();
            SeedStudent();
            SeedDemoProgram();
            SeedStudentEnrollment();
            SeedDemoApplicants();
        }

        private bool TryGetCredentials(string prefix, out string code, out string password)
        {
            code = config[$"{prefix}Code"] ?? "";
            password = config[$"{prefix}Password"] ?? "";
            return !string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(password);
        }

        private Employees BuildEmployee(string code, string password, string lastName, UserRole role,
            char sexe, DateOnly birthDay, int nas, string phone, string address) => new()
            {
                Code = code,
                LegalStatus = LegalStatus.Citizen,
                BirthDay = birthDay,
                FirstName = "Demo",
                IsValidated = true,
                LastName = lastName,
                Nas = nas,
                Nationality = "Canadian",
                PersonalEmail = $"{lastName.ToLower()}@demo.ca",
                PhoneNumber = phone,
                ProfessionalEmail = $"{lastName.ToLower()}.demo@myua.ca",
                Pwd = _authService.HashPassword(code, password),
                Sexe = sexe,
                StreetAddress = address,
                UserRole = role,
                IsDemo = true
            };

        private void SeedAdmin()
        {
            if (!TryGetCredentials("Admin", out var code, out var password)) return;
            if (_dataContext.Employees.Any(e => e.Code == code)) return;

            _dataContext.Employees.Add(BuildEmployee(code, password, "Admin", UserRole.Admin,
                'M', new DateOnly(1990, 10, 1), 987987987, "5149876543", "123 rue Demo, Montréal, QC"));
            _dataContext.SaveChanges();
        }

        private void SeedDirector()
        {
            if (!TryGetCredentials("Director", out var code, out var password)) return;
            if (_dataContext.Employees.Any(e => e.Code == code)) return;

            _dataContext.Employees.Add(BuildEmployee(code, password, "Director", UserRole.Director,
                'F', new DateOnly(1990, 10, 1), 947628346, "5149876543", "123 rue Demo, Montréal, QC"));
            _dataContext.SaveChanges();
        }

        private void SeedProfessor()
        {
            if (!TryGetCredentials("Professor", out var code, out var password)) return;
            if (_dataContext.Employees.Any(e => e.Code == code)) return;

            _dataContext.Employees.Add(BuildEmployee(code, password, "Professor", UserRole.Professor,
                'M', new DateOnly(1990, 5, 13), 524698317, "5149357894", "456 rue Demo, Montréal, QC"));
            _dataContext.SaveChanges();
        }

        private void SeedStudent()
        {
            if (!TryGetCredentials("Student", out var code, out var password)) return;
            if (_dataContext.Users.Any(u => u.PermanentCode == code)) return;

            _dataContext.Users.Add(new Users
            {
                PermanentCode = code,
                LegalStatus = LegalStatus.Citizen,
                BirthDay = new DateOnly(2004, 2, 21),
                FirstName = "Demo",
                LastName = "Student",
                Nas = 253697415,
                Nationality = "Canadian",
                PersonalEmail = "student@demo.ca",
                PhoneNumber = "5149876543",
                ProfessionalEmail = "student.demo@myua.ca",
                Pwd = _authService.HashPassword(code, password),
                Sexe = '-',
                StreetAddress = "789 rue Demo, Montréal, QC",
                UserRole = UserRole.Student,
                IsDemo = true
            });
            _dataContext.SaveChanges();
        }

        private void SeedDemoProgram()
        {
            var adminCode = config["AdminCode"];
            if (string.IsNullOrWhiteSpace(adminCode)) return;
            if (!_dataContext.Employees.Any(e => e.Code == adminCode)) return;
            if (_dataContext.Programs.Any(p => p.Title == DemoProgramTitle)) return;

            _dataContext.Programs.Add(new Programs
            {
                Title = DemoProgramTitle,
                ProgramName = "Informatique (démo)",
                Descriptions = "Programme fictif pour la démonstration.",
                Grade = Grade.Bachelor,
                Department = "Informatique",
                Faculty = "Sciences",
                EmployeeCode = adminCode
            });
            _dataContext.SaveChanges();
        }

        // L'étudiant démo est inscrit : il peut se connecter et voir le dashboard
        private void SeedStudentEnrollment()
        {
            var code = config["StudentCode"];
            if (string.IsNullOrWhiteSpace(code)) return;
            if (!_dataContext.Users.Any(u => u.PermanentCode == code)) return;
            if (!_dataContext.Programs.Any(p => p.Title == DemoProgramTitle)) return;
            if (_dataContext.UserProgramEnrollments.Any(e => e.PermanentCode == code && e.Title == DemoProgramTitle)) return;

            var now = DateTime.UtcNow;
            _dataContext.UserProgramEnrollments.Add(new UserProgramEnrollment
            {
                PermanentCode = code,
                Title = DemoProgramTitle,
                Status = ApplicationStatus.Enrolled,
                AppliedAt = now,
                ReviewedAt = now,
                ReviewedByCode = "SEED",   // les contraintes exigent ReviewedAt et ReviewedByCode ensemble
                RespondedAt = now,
                EnrollmentDate = now,
                EndDateEstimate = DateOnly.FromDateTime(now).AddYears(3)
            });
            _dataContext.SaveChanges();
        }

        // Deux dossiers à traiter, REMIS À ZÉRO à chaque démarrage : la démo reste rejouable
        private void SeedDemoApplicants()
        {
            if (!_dataContext.Programs.Any(p => p.Title == DemoProgramTitle)) return;

            foreach (var (code, firstName) in DemoApplicants)
            {
                if (!_dataContext.Users.Any(u => u.PermanentCode == code))
                {
                    _dataContext.Users.Add(new Users
                    {
                        PermanentCode = code,
                        FirstName = firstName,
                        LastName = "Exemple",
                        BirthDay = new DateOnly(2005, 5, 5),
                        LegalStatus = LegalStatus.Citizen,
                        Nationality = "Canadian",
                        PersonalEmail = $"{code.ToLower()}@example.com",
                        ProfessionalEmail = $"{code.ToLower()}.pro@example.com",
                        PhoneNumber = "5140000000",
                        Sexe = '-',
                        StreetAddress = "1 rue Démo, Montréal, QC",
                        UserRole = UserRole.Student,
                        IsDemo = true,
                        Pwd = _authService.HashPassword(code, Guid.NewGuid().ToString("N"))
                    });
                    _dataContext.SaveChanges();
                }

                var e = _dataContext.UserProgramEnrollments
                    .FirstOrDefault(x => x.PermanentCode == code && x.Title == DemoProgramTitle);

                if (e == null)
                {
                    _dataContext.UserProgramEnrollments.Add(new UserProgramEnrollment
                    {
                        PermanentCode = code,
                        Title = DemoProgramTitle,
                        Status = ApplicationStatus.Pending,
                        AppliedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    e.Status = ApplicationStatus.Pending;
                    e.ReviewedAt = null;
                    e.ReviewedByCode = null;
                    e.RespondedAt = null;
                    e.RefusalReason = null;
                    e.EnrollmentDate = null;
                    e.EndDateEstimate = null;
                }
            }
            _dataContext.SaveChanges();
        }
    }
}