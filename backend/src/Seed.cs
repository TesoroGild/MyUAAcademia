using MyUAAcademiaB.Authorization;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB
{
    public class Seed(DataContext dataContext, IAuthService authService)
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
            // l'ordre compte : le programme référence l'admin, les inscriptions référencent programme et étudiants
            SeedDemoAccounts();
            SeedDemoContracts();
            SeedDemoProgram();
            SeedStudentEnrollment();
            SeedDemoApplicants();
        }

        private Employees BuildEmployee(string code, string password, string lastName, UserRole role,
            char sexe, DateOnly birthDay, int nas, string phone, string address) => new()
            {
                Code = code,
                LegalStatus = LegalStatus.Citizen,
                BirthDay = birthDay,
                FirstName = "Demo",
                CreatedAt = DateTime.UtcNow,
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

        // 2 comptes par rôle, mots de passe aléatoires : on y entre uniquement via demo-login
        private void SeedDemoAccounts()
        {
            var employeeRoles = new Dictionary<string, UserRole>
            {
                ["admin"] = UserRole.Admin,
                ["director"] = UserRole.Director,
                ["secretary"] = UserRole.Secretary,
                ["professor"] = UserRole.Professor
            };

            var n = 0;
            foreach (var (role, userRole) in employeeRoles)
            {
                foreach (var code in DemoAccounts.Codes[role])
                {
                    n++;
                    if (_dataContext.Employees.Any(e => e.Code == code)) continue;

                    // le nom de famille dérive du code : e-mails uniques (admin001@demo.ca…)
                    var lastName = $"{userRole}{code[^3..]}";
                    _dataContext.Employees.Add(BuildEmployee(code, Guid.NewGuid().ToString("N"), lastName, userRole,
                        'M', new DateOnly(1990, 1, 1), 900000000 + n, "5140000000", "1 rue Demo, Montréal, QC"));
                }
            }
            _dataContext.SaveChanges();

            foreach (var code in DemoAccounts.Codes["student"])
            {
                if (_dataContext.Users.Any(u => u.PermanentCode == code)) continue;

                var suffix = code[^3..];
                _dataContext.Users.Add(new Users
                {
                    PermanentCode = code,
                    LegalStatus = LegalStatus.Citizen,
                    BirthDay = new DateOnly(2004, 6, 15),
                    FirstName = "Demo",
                    LastName = $"Student{suffix}",
                    Nas = 910000000 + int.Parse(suffix),
                    Nationality = "Canadian",
                    PersonalEmail = $"student{suffix}@demo.ca",
                    PhoneNumber = "5140000000",
                    ProfessionalEmail = $"student{suffix}.demo@myua.ca",
                    Pwd = _authService.HashPassword(code, Guid.NewGuid().ToString("N")),
                    Sexe = '-',
                    StreetAddress = "1 rue Demo, Montréal, QC",
                    UserRole = UserRole.Student,
                    IsDemo = true
                });
            }
            _dataContext.SaveChanges();
        }

        // Un poste démo par rôle ; direction, secrétariat et professeur démo y sont attribués sans date de fin.
        // L'admin démo n'a pas de contrat (exempté). Rattrape aussi les comptes démo créés avant les contrats.
        private static readonly (string Role, string ContractCode, string JobTitle, UserRole GrantedRole)[] DemoContracts =
        [
            ("director", "DEMO-CTR-DIR", "Direction (démo)", UserRole.Director),
            ("secretary", "DEMO-CTR-SEC", "Secrétariat (démo)", UserRole.Secretary),
            ("professor", "DEMO-CTR-PRO", "Professeur (démo)", UserRole.Professor)
        ];

        private void SeedDemoContracts()
        {
            var adminCode = DemoAccounts.Codes["admin"][0];
            if (!_dataContext.Employees.Any(e => e.Code == adminCode)) return;

            foreach (var (role, contractCode, jobTitle, grantedRole) in DemoContracts)
            {
                if (!_dataContext.Contracts.Any(c => c.Code == contractCode))
                {
                    _dataContext.Contracts.Add(new Contracts
                    {
                        Code = contractCode,
                        JobTitle = jobTitle,
                        Department = "Informatique",
                        Faculty = "Sciences",
                        Description = "Poste fictif pour la démonstration.",
                        Availability = "Lundi au vendredi",
                        BaseSalary = "60000",
                        MaximumWage = "80000",
                        MinimumWage = 50000,
                        NumberOfHours = 35,
                        StartingDate = new DateOnly(2026, 1, 1),
                        TypeOfEmployment = EmploymentType.FullTime,
                        TypeOfOffer = OfferType.Permanent,
                        WorkShift = WorkShift.Day,
                        GrantedRole = grantedRole
                    });
                    _dataContext.SaveChanges();
                }
                else
                {
                    // Postes démo créés avant GrantedRole : la migration les a mis à Professor
                    var existing = _dataContext.Contracts.First(c => c.Code == contractCode);
                    if (existing.GrantedRole != grantedRole)
                    {
                        existing.GrantedRole = grantedRole;
                        _dataContext.SaveChanges();
                    }
                }

                foreach (var code in DemoAccounts.Codes[role])
                {
                    if (!_dataContext.Employees.Any(e => e.Code == code)) continue;
                    if (_dataContext.EmployeesContracts.Any(ec => ec.EmpCode == code)) continue;

                    _dataContext.EmployeesContracts.Add(new EmployeesContracts
                    {
                        EmpCode = code,
                        ContractCode = contractCode,
                        RealStartingDate = new DateOnly(2026, 1, 1),
                        RealEndDate = null,
                        RealSalary = "60000",
                        AssignedAt = DateTime.UtcNow,
                        AssignedByCode = adminCode
                    });
                }
            }
            _dataContext.SaveChanges();
        }

        private void SeedDemoProgram()
        {
            var adminCode = DemoAccounts.Codes["admin"][0];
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

        // Les étudiants démo sont inscrits : ils peuvent se connecter et voir le dashboard
        private void SeedStudentEnrollment()
        {
            if (!_dataContext.Programs.Any(p => p.Title == DemoProgramTitle)) return;

            foreach (var code in DemoAccounts.Codes["student"])
            {
                if (!_dataContext.Users.Any(u => u.PermanentCode == code)) continue;
                if (_dataContext.UserProgramEnrollments.Any(e => e.PermanentCode == code && e.Title == DemoProgramTitle)) continue;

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
            }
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