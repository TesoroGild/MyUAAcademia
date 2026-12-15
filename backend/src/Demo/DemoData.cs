using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MyUAAcademiaB.Authorization;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Services;

namespace MyUAAcademiaB.Demo
{
    // Les trois sessions de la démo, calculées à partir de la date du jour : la démo ne vieillit pas
    public record DemoSessions(SessionCalendarInfo Previous, SessionCalendarInfo Current, SessionCalendarInfo Next);

    public record DemoResetReport(DemoSessions Sessions, int Seances)
    {
        public override string ToString() =>
            $"Démo remise à zéro : {Seances} séances ({Sessions.Previous.Label} terminée, " +
            $"{Sessions.Current.Label} en cours, {Sessions.Next.Label} à venir).";
    }

    // Remet les données de la démo dans leur état d'origine : catalogue (salles, cours, séances),
    // inscriptions, notes et factures des étudiants démo, profils et dossiers d'admission démo.
    // Appelée au démarrage et chaque nuit. Ne touche à aucune donnée réelle.
    public class DemoData(DataContext db, ISessionCalendar calendar, IOptions<SessionsOptions> sessions)
    {
        private record Room(string Name, string Type, int Capacity);
        private record Course(string Sigle, string FullName, double Price);
        private record Slot(string Sigle, string Room, string Day, string Start, string End, string? Professor);

        private static readonly string Admin = DemoAccounts.Codes["admin"][0];
        private static readonly string Professor1 = DemoAccounts.Codes["professor"][0];
        private static readonly string Professor2 = DemoAccounts.Codes["professor"][1];
        private static readonly string[] Students = DemoAccounts.Codes["student"];

        private static readonly Room[] CatalogueRooms =
        [
            new("DEMO-A101", "Salle de cours", 40),
            new("DEMO-B202", "Salle de séminaire", 25),
            new("DEMO-LAB1", "Laboratoire informatique", 30)
        ];

        private static readonly Course[] CatalogueCourses =
        [
            new("DEMO1001", "Introduction à la programmation", 350),
            new("DEMO1002", "Mathématiques discrètes", 325),
            new("DEMO2001", "Structures de données", 375),
            new("DEMO2002", "Bases de données", 375),
            new("DEMO2003", "Réseaux informatiques", 350),
            new("DEMO3001", "Génie logiciel", 400),
            new("DEMO3002", "Développement web", 400),
            new("DEMO3003", "Systèmes d'exploitation", 375),
            new("DEMO3004", "Sécurité informatique", 400)
        ];

        // Un sigle par session : le bulletin est rattaché au couple (étudiant, sigle).
        // Pas de lundi à 9 h : c'est le créneau des séances créées par les tests full-stack.
        private static readonly Slot[] PreviousSlots =
        [
            new("DEMO1001", "DEMO-A101", "Mardi", "09:00", "12:00", Professor1),
            new("DEMO1002", "DEMO-B202", "Jeudi", "13:00", "16:00", Professor2)
        ];

        private static readonly Slot[] CurrentSlots =
        [
            new("DEMO2001", "DEMO-A101", "Mardi", "09:00", "12:00", Professor1),
            new("DEMO2002", "DEMO-LAB1", "Mercredi", "13:00", "16:00", Professor1),
            new("DEMO2003", "DEMO-A101", "Jeudi", "09:00", "12:00", Professor2)
        ];

        // Ouverts à l'inscription ; une séance sans professeur, comme le permet la création de séance
        private static readonly Slot[] NextSlots =
        [
            new("DEMO3001", "DEMO-A101", "Mardi", "09:00", "12:00", Professor1),
            new("DEMO3002", "DEMO-LAB1", "Mercredi", "13:00", "16:00", Professor1),
            new("DEMO3003", "DEMO-B202", "Jeudi", "13:00", "16:00", Professor2),
            new("DEMO3004", "DEMO-A101", "Vendredi", "09:00", "12:00", null)
        ];

        // Notes de la session terminée, dans l'ordre de PreviousSlots, pour chaque étudiant démo
        private static readonly double[][] PreviousGrades = [[88, 79], [92, 71]];

        private static readonly (string FileName, string FileType, string Title)[] ApplicantFiles =
        [
            ("piece-identite.pdf", "Preuve d'identité", "Pièce d'identité"),
            ("releves-scolaires.pdf", "Relevés scolaires", "Relevés scolaires")
        ];

        public static IReadOnlyList<string> CourseSigles => [.. CatalogueCourses.Select(c => c.Sigle)];
        public static IReadOnlyList<string> RoomNames => [.. CatalogueRooms.Select(r => r.Name)];

        // Session précédente, en cours (la dernière commencée) et suivante, autour de la date du jour
        public DemoSessions PlanSessions()
        {
            var today = calendar.Today();
            var definitions = sessions.Value.Definitions.Count > 0 ? sessions.Value.Definitions : SessionsOptions.Quebec().Definitions;

            var all = Enumerable.Range(today.Year - 1, 3)
                .SelectMany(year => definitions.Select(d => calendar.Find(d.Name, year)))
                .OfType<SessionCalendarInfo>()
                .OrderBy(s => s.Start)
                .ToList();
            var current = all.FindLastIndex(s => s.Start <= today);

            return new(all[current - 1], all[current], all[current + 1]);
        }

        // Null si le seed n'a pas encore créé l'admin et le programme démo
        public DemoResetReport? Reset()
        {
            if (!db.Employees.Any(e => e.Code == Admin) || !db.Programs.Any(p => p.Title == Seed.DemoProgramTitle))
                return null;

            var plan = PlanSessions();

            // Tout ou rien : une remise à zéro interrompue ne laisse pas une démo à moitié vide
            using var transaction = db.Database.BeginTransaction();

            ClearActivity();
            ResetProfiles();
            ResetProgramEnrollments(plan);
            UpsertCatalogue();

            var previous = Schedule(PreviousSlots, plan.Previous);
            var current = Schedule(CurrentSlots, plan.Current);
            var next = Schedule(NextSlots, plan.Next);

            EnrollStudents(plan, previous, current, next);
            ResetApplicantFiles();

            db.SaveChanges();
            transaction.Commit();

            return new(plan, previous.Count + current.Count + next.Count);
        }

        // Ce que les visiteurs ont pu ajouter : inscriptions, notes, factures, candidatures ailleurs, séances démo
        private void ClearActivity()
        {
            var sigles = CourseSigles.ToList();
            var students = Students.ToList();
            var people = students.Concat(Seed.DemoApplicants.Select(a => a.Code)).ToList();
            var seances = db.ClassesCourses.Where(cc => sigles.Contains(cc.CourseSigle)).Select(cc => cc.Id).ToList();

            db.UserCourses.Where(uc => students.Contains(uc.PermanentCode) || seances.Contains(uc.CCourseId)).ExecuteDelete();
            db.ClassesCourses.Where(cc => sigles.Contains(cc.CourseSigle)).ExecuteDelete();
            db.Bulletins.Where(b => students.Contains(b.PermanentCode) || sigles.Contains(b.Sigle)).ExecuteDelete();
            db.Bills.Where(b => students.Contains(b.PermanentCode)).ExecuteDelete();
            db.UserProgramEnrollments
                .Where(e => people.Contains(e.PermanentCode) && e.Title != Seed.DemoProgramTitle)
                .ExecuteDelete();
        }

        private void ResetProfiles()
        {
            foreach (var (role, userRole) in DemoProfiles.EmployeeRoles)
            {
                var codes = DemoAccounts.Codes[role].ToList();
                foreach (var employee in db.Employees.Where(e => codes.Contains(e.Code!)).ToList())
                    DemoProfiles.ApplyEmployee(employee, userRole);
            }

            var students = Students.ToList();
            foreach (var student in db.Users.Where(u => students.Contains(u.PermanentCode!)).ToList())
                DemoProfiles.ApplyStudent(student);

            foreach (var (code, firstName) in Seed.DemoApplicants)
                if (db.Users.FirstOrDefault(u => u.PermanentCode == code) is { } applicant)
                    DemoProfiles.ApplyApplicant(applicant, firstName);

            // Un compte démo suspendu ou un poste démo terminé couperait l'accès au rôle
            var employees = DemoAccounts.Codes.Where(kv => kv.Key != "student").SelectMany(kv => kv.Value).ToList();
            foreach (var assignment in db.EmployeesContracts
                .Where(ec => employees.Contains(ec.EmpCode) && ec.ContractCode.StartsWith("DEMO-CTR-")).ToList())
                assignment.RealEndDate = null;

            db.SaveChanges();
        }

        // Étudiants démo inscrits au programme démo depuis la session précédente
        private void ResetProgramEnrollments(DemoSessions plan)
        {
            var since = Noon(plan.Previous.OpensAt.AddMonths(-1));

            foreach (var code in Students)
            {
                if (!db.Users.Any(u => u.PermanentCode == code)) continue;

                var enrollment = db.UserProgramEnrollments.FirstOrDefault(e => e.PermanentCode == code && e.Title == Seed.DemoProgramTitle);
                if (enrollment is null)
                {
                    enrollment = new UserProgramEnrollment { PermanentCode = code, Title = Seed.DemoProgramTitle };
                    db.UserProgramEnrollments.Add(enrollment);
                }

                enrollment.Status = ApplicationStatus.Enrolled;
                enrollment.AppliedAt = since;
                enrollment.ReviewedAt = since;
                enrollment.ReviewedByCode = "SEED";   // les contraintes exigent ReviewedAt et ReviewedByCode ensemble
                enrollment.RespondedAt = since;
                enrollment.RefusalReason = null;
                enrollment.EnrollmentDate = since;
                enrollment.EndDateEstimate = DateOnly.FromDateTime(since).AddYears(3);
                enrollment.RealEndDate = null;
                enrollment.HasFinished = false;
            }
            db.SaveChanges();
        }

        private void UpsertCatalogue()
        {
            foreach (var room in CatalogueRooms)
            {
                var entity = db.Classes.FirstOrDefault(c => c.ClasseName == room.Name);
                if (entity is null)
                {
                    entity = new Classes { ClasseName = room.Name };
                    db.Classes.Add(entity);
                }
                entity.TypeOfClasse = room.Type;
                entity.Capacity = room.Capacity;
                entity.EmployeeCode = Admin;
            }

            foreach (var course in CatalogueCourses)
            {
                var entity = db.Courses.FirstOrDefault(c => c.Sigle == course.Sigle);
                if (entity is null)
                {
                    entity = new Courses { Sigle = course.Sigle };
                    db.Courses.Add(entity);
                }
                entity.FullName = course.FullName;
                entity.Price = course.Price;
                entity.Credits = 3;
                entity.Winter = 1;
                entity.Summer = 1;
                entity.Autumn = 1;
                entity.EmployeeCode = Admin;
                entity.ProgramTitle = Seed.DemoProgramTitle;
            }
            db.SaveChanges();
        }

        // Un vrai admin peut avoir pris une salle démo ou un professeur démo sur un créneau de la démo
        // (créé quand la démo occupait d'autres sessions) : salle prise, la séance démo saute ;
        // professeur pris, elle reste sans professeur. Sinon l'index unique ferait échouer chaque remise à zéro.
        private List<ClassesCourses> Schedule(Slot[] slots, SessionCalendarInfo session)
        {
            var year = session.Year.ToString();
            var taken = db.ClassesCourses
                .Where(cc => cc.SessionCourse == session.Session && cc.YearCourse == year)
                .Select(cc => new { cc.ClasseName, cc.TaughtBy, cc.Jours, cc.StartTime })
                .ToList();

            var seances = new List<ClassesCourses>();
            foreach (var s in slots)
            {
                var sameSlot = taken.Where(t => t.Jours == s.Day && t.StartTime == s.Start).ToList();
                if (sameSlot.Any(t => t.ClasseName == s.Room)) continue;

                seances.Add(new ClassesCourses
                {
                    CourseSigle = s.Sigle,
                    ClasseName = s.Room,
                    Jours = s.Day,
                    StartTime = s.Start,
                    EndTime = s.End,
                    SessionCourse = session.Session,
                    YearCourse = year,
                    EmployeeCode = Admin,
                    TaughtBy = sameSlot.Any(t => t.TaughtBy != null && t.TaughtBy == s.Professor) ? null : s.Professor
                });
            }

            db.ClassesCourses.AddRange(seances);
            db.SaveChanges();
            return seances;
        }

        // Session précédente : notes et facture payée. Session en cours : notes à saisir par le professeur,
        // facture à payer (le premier étudiant n'a rien payé, le second la moitié). Session suivante : inscrit à
        // deux cours (facture impayée), les autres restent libres pour essayer l'inscription.
        private const int NextSessionCourses = 2;

        private void EnrollStudents(DemoSessions plan, List<ClassesCourses> previous, List<ClassesCourses> current,
            List<ClassesCourses> next)
        {
            var today = calendar.Today();
            var prices = CatalogueCourses.ToDictionary(c => c.Sigle, c => c.Price);

            for (var i = 0; i < Students.Length; i++)
            {
                var code = Students[i];
                if (!db.Users.Any(u => u.PermanentCode == code)) continue;

                for (var j = 0; j < previous.Count; j++)
                {
                    Enroll(code, previous[j], Noon(plan.Previous.OpensAt.AddDays(3)));
                    var grade = PreviousGrades[i % PreviousGrades.Length][j];
                    db.Bulletins.Add(new Bulletins
                    {
                        PermanentCode = code,
                        Sigle = previous[j].CourseSigle,
                        Grade = grade,
                        Mention = BulletinService.MentionFor(grade)
                    });
                }

                foreach (var seance in current)
                {
                    Enroll(code, seance, Noon(plan.Current.OpensAt.AddDays(3)));
                    db.Bulletins.Add(new Bulletins { PermanentCode = code, Sigle = seance.CourseSigle });
                }

                var upcoming = next.Take(NextSessionCourses).ToList();
                foreach (var seance in upcoming)
                {
                    Enroll(code, seance, Noon(today));
                    db.Bulletins.Add(new Bulletins { PermanentCode = code, Sigle = seance.CourseSigle });
                }

                var paidIssue = Noon(plan.Previous.OpensAt.AddDays(3));
                var paid = Bill(code, plan.Previous, previous.Sum(cc => prices[cc.CourseSigle]), paidIssue, Noon(plan.Previous.Start));
                paid.AmountPaid = Total(paid);
                paid.DateOfPaiement = paidIssue.AddDays(7);

                var dueIssue = Noon(plan.Current.OpensAt.AddDays(3));
                var due = Bill(code, plan.Current, current.Sum(cc => prices[cc.CourseSigle]), dueIssue, Noon(today.AddDays(30)));
                if (i % 2 == 1)
                {
                    due.AmountPaid = Math.Round(Total(due) / 2);
                    due.DateOfPaiement = dueIssue.AddDays(10);
                }

                if (upcoming.Count > 0)
                {
                    var deadline = plan.Next.Start > today.AddDays(30) ? plan.Next.Start : today.AddDays(30);
                    Bill(code, plan.Next, upcoming.Sum(cc => prices[cc.CourseSigle]), Noon(today), Noon(deadline));
                }
            }
        }

        private void Enroll(string code, ClassesCourses seance, DateTime enrolledAt) =>
            db.UserCourses.Add(new UserCourse
            {
                PermanentCode = code,
                CCourseId = seance.Id,
                EnrolledAt = enrolledAt,
                IsLateRegistration = false
            });

        private Bills Bill(string code, SessionCalendarInfo session, double amount, DateTime issuedAt, DateTime deadline)
        {
            var bill = new Bills
            {
                PermanentCode = code,
                SessionStudy = session.Session,
                YearStudy = session.Year.ToString(),
                DateOfIssue = issuedAt,
                DeadLine = deadline,
                Amount = amount,
                GeneralExpenses = UserCourseService.GeneralExpenses,
                SportsAdministrationFees = UserCourseService.SportsAdministrationFees,
                DentalInsurance = UserCourseService.DentalInsurance,
                InsuranceFees = UserCourseService.InsuranceFees,
                RefundsAndAdjustments = UserCourseService.RefundsAndAdjustments
            };
            db.Bills.Add(bill);
            return bill;
        }

        // Même calcul que le front (calcTotal) : cours et frais, moins les remboursements
        private static double Total(Bills b) =>
            (b.Amount ?? 0) + (b.GeneralExpenses ?? 0) + (b.SportsAdministrationFees ?? 0)
            + (b.DentalInsurance ?? 0) + (b.InsuranceFees ?? 0) - (b.RefundsAndAdjustments ?? 0);

        // Les dossiers d'admission démo ont leurs pièces, même après un redéploiement (disque effacé)
        private void ResetApplicantFiles()
        {
            foreach (var (code, firstName) in Seed.DemoApplicants)
            {
                if (!db.Users.Any(u => u.PermanentCode == code)) continue;

                var folder = FileService.AdmissionFolderOf(code);
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
                Directory.CreateDirectory(folder);

                db.StudentFiles.Where(f => f.StudentCode == code).ExecuteDelete();

                foreach (var (fileName, fileType, title) in ApplicantFiles)
                {
                    File.WriteAllBytes(Path.Combine(folder, fileName),
                        DemoPdf.Create(title, $"{firstName} Exemple ({code})", "Document fictif pour la démonstration."));

                    db.StudentFiles.Add(new StudentFiles
                    {
                        FileCode = Guid.NewGuid().ToString("N"),
                        StudentCode = code,
                        FileName = fileName,
                        ContentType = "application/pdf",
                        FileType = fileType,
                        UploadedAt = DateTime.UtcNow
                    });
                }
            }
        }

        private static DateTime Noon(DateOnly day) => DateTime.SpecifyKind(day.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc);
    }
}
