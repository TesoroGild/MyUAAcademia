using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MyUAAcademiaB;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Demo;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Services;
using Npgsql;

namespace databases
{
    // La démo telle qu'un recruteur la trouve : un catalogue, des cours suivis, des notes, des factures,
    // et le même état chaque matin, quoi qu'aient fait les visiteurs de la veille.
    // Chaque test a sa propre base : la remise à zéro valide sa transaction, la fixture ne pourrait pas l'annuler.
    [Collection(PostgresCollection.Name)]
    public class DemoDataTests(PostgresFixture postgres)
    {
        private const string Student1 = "DEMO-STU-001", Student2 = "DEMO-STU-002", Professor1 = "DEMO-PRO-001";

        // 15 décembre 2026, midi à Toronto : Été 2026 terminée, Automne 2026 en cours, Hiver 2027 ouverte à l'inscription
        private static readonly DateTimeOffset December15 = new(2026, 12, 15, 17, 0, 0, TimeSpan.Zero);

        private sealed class FixedClock(DateTimeOffset now) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => now;
        }

        private async Task<string> SeededDatabase(string name)
        {
            var connectionString = new NpgsqlConnectionStringBuilder(postgres.ConnectionString) { Database = name }.ToString();
            await using var db = PostgresFixture.NewContext(connectionString);
            await db.Database.MigrateAsync();
            new Seed(db, new AuthService(null!, null!)).SeedDataContext();
            return connectionString;
        }

        private static DemoData DemoOn(DataContext db, DateTimeOffset now)
        {
            var options = Options.Create(SessionsOptions.Quebec());
            return new DemoData(db, new SessionCalendar(options, new FixedClock(now)), options);
        }

        private static DemoResetReport Reset(string connectionString, DateTimeOffset now)
        {
            using var db = PostgresFixture.NewContext(connectionString);
            var report = DemoOn(db, now).Reset();
            report.Should().NotBeNull();
            return report!;
        }

        private static double Total(Bills b) =>
            b.Amount!.Value + b.GeneralExpenses!.Value + b.SportsAdministrationFees!.Value
            + b.DentalInsurance!.Value + b.InsuranceFees!.Value - b.RefundsAndAdjustments!.Value;

        // Tout ce qu'un visiteur voit de la démo, sous une forme comparable d'un passage à l'autre
        private static List<string> Snapshot(DataContext db)
        {
            var sigles = DemoData.CourseSigles.ToList();
            var people = new[] { Student1, Student2, "DEMO-APP-001", "DEMO-APP-002" };
            var rows = new List<string>();

            rows.AddRange(db.ClassesCourses.Where(cc => sigles.Contains(cc.CourseSigle))
                .Select(cc => $"séance {cc.CourseSigle} {cc.SessionCourse} {cc.YearCourse} {cc.ClasseName} {cc.Jours} {cc.StartTime}-{cc.EndTime} {cc.TaughtBy}"));
            rows.AddRange(db.UserCourses.Where(uc => people.Contains(uc.PermanentCode))
                .Select(uc => $"inscription {uc.PermanentCode} {uc.ClassesCourses.CourseSigle} {uc.ClassesCourses.SessionCourse} {uc.ClassesCourses.YearCourse}"));
            rows.AddRange(db.Bulletins.Where(b => people.Contains(b.PermanentCode))
                .Select(b => $"bulletin {b.PermanentCode} {b.Sigle} {b.Grade} {b.Mention}"));
            rows.AddRange(db.Bills.Where(b => people.Contains(b.PermanentCode))
                .Select(b => $"facture {b.PermanentCode} {b.SessionStudy} {b.YearStudy} {b.Amount} {b.AmountPaid} {b.DeadLine} {b.DateOfPaiement}"));
            rows.AddRange(db.UserProgramEnrollments.Where(e => people.Contains(e.PermanentCode))
                .Select(e => $"programme {e.PermanentCode} {e.Title} {e.Status}"));
            rows.AddRange(db.Users.Where(u => people.Contains(u.PermanentCode!))
                .Select(u => $"profil {u.PermanentCode} {u.FirstName} {u.LastName} {u.StreetAddress} {u.PhoneNumber} {u.PersonalEmail}"));
            rows.AddRange(db.Employees.Where(e => e.IsDemo)
                .Select(e => $"profil {e.Code} {e.LastName} {e.StreetAddress} {e.IsSuspended}"));
            rows.AddRange(db.StudentFiles.Where(f => people.Contains(f.StudentCode))
                .Select(f => $"pièce {f.StudentCode} {f.FileName} {f.FileType}"));

            return [.. rows.Order()];
        }

        private static readonly byte[] PdfHeader = "%PDF-"u8.ToArray();

        [Fact]
        public async Task Reset_BuildsADemoWithSomethingOnEveryPage()
        {
            var connectionString = await SeededDatabase("demo_playable");

            var report = Reset(connectionString, December15);

            report.Sessions.Previous.Label.Should().Be("Été 2026");
            report.Sessions.Current.Label.Should().Be("Automne 2026");
            report.Sessions.Next.Label.Should().Be("Hiver 2027");
            report.Seances.Should().Be(9);

            await using var db = PostgresFixture.NewContext(connectionString);

            // Le catalogue : salles et cours du programme démo
            var rooms = DemoData.RoomNames.ToList();
            (await db.Classes.CountAsync(c => rooms.Contains(c.ClasseName))).Should().Be(3);
            (await db.Courses.CountAsync(c => c.ProgramTitle == Seed.DemoProgramTitle)).Should().Be(9);

            foreach (var student in new[] { Student1, Student2 })
            {
                // Mes cours : la session terminée, la session en cours, et deux cours de la session à venir
                var courses = await db.UserCourses.Where(uc => uc.PermanentCode == student)
                    .Select(uc => uc.ClassesCourses.SessionCourse + " " + uc.ClassesCourses.YearCourse).ToListAsync();
                courses.Should().HaveCount(7);
                courses.Count(s => s == "Été 2026").Should().Be(2);
                courses.Count(s => s == "Automne 2026").Should().Be(3);
                courses.Count(s => s == "Hiver 2027").Should().Be(2);

                // Mes notes : celles de la session terminée ; les autres attendent le professeur
                var bulletins = await db.Bulletins.Where(b => b.PermanentCode == student).ToListAsync();
                bulletins.Count(b => b.Grade != null && b.Mention != null).Should().Be(2);
                bulletins.Count(b => b.Grade == null).Should().Be(5);

                // Mes factures : la session terminée est payée ; celle de la session à venir ne l'est pas
                var bills = await db.Bills.Where(b => b.PermanentCode == student).ToListAsync();
                bills.Should().HaveCount(3);
                var upcoming = bills.Single(b => b.SessionStudy == "Hiver" && b.YearStudy == "2027");
                upcoming.AmountPaid.Should().BeNull();
                upcoming.Amount.Should().Be(400 + 400);
                var previous = bills.Single(b => b.SessionStudy == "Été");
                previous.AmountPaid.Should().Be(Total(previous));
                previous.Amount.Should().Be(350 + 325);
            }

            // La facture en cours reste à payer : rien pour le premier étudiant, la moitié pour le second
            var due1 = await db.Bills.SingleAsync(b => b.PermanentCode == Student1 && b.SessionStudy == "Automne");
            var due2 = await db.Bills.SingleAsync(b => b.PermanentCode == Student2 && b.SessionStudy == "Automne");
            due1.AmountPaid.Should().BeNull();
            due2.AmountPaid.Should().BeGreaterThan(0).And.BeLessThan(Total(due2));
            due1.DeadLine.Should().BeAfter(December15.UtcDateTime, because: "une facture déjà en retard dès le matin gâcherait la démo");
            due1.DeadLine.Kind.Should().Be(DateTimeKind.Utc);

            // Le professeur démo a des cours en cours, avec des étudiants à noter
            var taught = await db.ClassesCourses
                .Where(cc => cc.TaughtBy == Professor1 && cc.SessionCourse == "Automne" && cc.YearCourse == "2026")
                .Select(cc => cc.UserCourse!.Count).ToListAsync();
            taught.Should().HaveCount(2).And.OnlyContain(n => n == 2);

            // Hiver 2027 : quatre cours, dont un sans professeur ; deux restent libres pour essayer l'inscription
            var next = await db.ClassesCourses.Where(cc => cc.SessionCourse == "Hiver" && cc.YearCourse == "2027").ToListAsync();
            next.Should().HaveCount(4);
            next.Should().ContainSingle(cc => cc.TaughtBy == null);
            (await db.UserCourses.CountAsync(uc => uc.PermanentCode == Student1
                && (uc.ClassesCourses.CourseSigle == "DEMO3003" || uc.ClassesCourses.CourseSigle == "DEMO3004"))).Should().Be(0);

            // Les dossiers d'admission démo ont leurs pièces, sur le disque et en base
            foreach (var code in new[] { "DEMO-APP-001", "DEMO-APP-002" })
            {
                (await db.StudentFiles.CountAsync(f => f.StudentCode == code)).Should().Be(2);
                var files = Directory.GetFiles(FileService.AdmissionFolderOf(code));
                files.Should().HaveCount(2);
                files.Should().OnlyContain(f => File.ReadAllBytes(f).Take(5).SequenceEqual(PdfHeader));
            }
        }

        [Fact]
        public async Task Reset_UndoesWhatVisitorsDid()
        {
            var connectionString = await SeededDatabase("demo_undo");
            Reset(connectionString, December15);

            List<string> before;
            await using (var db = PostgresFixture.NewContext(connectionString))
            {
                before = Snapshot(db);

                // Une journée de visiteurs : profil modifié, inscription, paiement, notes, compte suspendu,
                // poste terminé, candidature acceptée, pièces effacées par un redéploiement
                var student = await db.Users.SingleAsync(u => u.PermanentCode == Student1);
                student.StreetAddress = "42 rue du Visiteur";
                student.PhoneNumber = "+15145550000";

                var winter = await db.ClassesCourses.SingleAsync(cc => cc.CourseSigle == "DEMO3004");
                db.UserCourses.Add(new UserCourse { PermanentCode = Student1, CCourseId = winter.Id, EnrolledAt = DateTime.UtcNow });

                var due = await db.Bills.SingleAsync(b => b.PermanentCode == Student1 && b.SessionStudy == "Automne");
                due.AmountPaid = Total(due);
                due.DateOfPaiement = DateTime.UtcNow;

                foreach (var bulletin in db.Bulletins.Where(b => b.Grade == null))
                {
                    bulletin.Grade = 55;
                    bulletin.Mention = Mention.DMinus;
                }

                (await db.Employees.SingleAsync(e => e.Code == Professor1)).IsSuspended = true;
                (await db.EmployeesContracts.SingleAsync(ec => ec.EmpCode == Professor1)).RealEndDate = new DateOnly(2026, 12, 1);

                var applicant = await db.UserProgramEnrollments.SingleAsync(e => e.PermanentCode == "DEMO-APP-001");
                applicant.Status = ApplicationStatus.Refused;

                await db.SaveChangesAsync();
                Directory.Delete(FileService.AdmissionFolderOf("DEMO-APP-002"), recursive: true);

                Snapshot(db).Should().NotEqual(before);
            }

            // La nuit : le seed (candidatures) puis la remise à zéro, comme DemoResetService.RunOnce
            await using (var db = PostgresFixture.NewContext(connectionString))
                new Seed(db, new AuthService(null!, null!)).SeedDataContext();
            Reset(connectionString, December15);

            await using (var db = PostgresFixture.NewContext(connectionString))
            {
                Snapshot(db).Should().Equal(before);
                (await db.EmployeesContracts.SingleAsync(ec => ec.EmpCode == Professor1)).RealEndDate.Should().BeNull();
                Directory.GetFiles(FileService.AdmissionFolderOf("DEMO-APP-002")).Should().HaveCount(2);
            }
        }

        [Fact]
        public async Task Reset_TwiceInARow_GivesTheSameDemo()
        {
            var connectionString = await SeededDatabase("demo_twice");

            Reset(connectionString, December15);
            List<string> first;
            await using (var db = PostgresFixture.NewContext(connectionString)) first = Snapshot(db);

            Reset(connectionString, December15);
            await using (var db = PostgresFixture.NewContext(connectionString)) Snapshot(db).Should().Equal(first);
        }

        // Les données réelles (créées par le vrai admin ou par les tests full-stack) ne bougent pas
        [Fact]
        public async Task Reset_LeavesRealDataAlone()
        {
            var connectionString = await SeededDatabase("demo_real_data");
            Reset(connectionString, December15);

            await using (var db = PostgresFixture.NewContext(connectionString))
            {
                var admin = await db.Employees.Select(e => e.Code).FirstAsync();
                db.Programs.Add(new Programs
                {
                    Title = "REAL-PRG",
                    ProgramName = "Programme réel",
                    Descriptions = "Réel",
                    Grade = Grade.Bachelor,
                    Department = "Informatique",
                    Faculty = "Sciences",
                    EmployeeCode = admin!
                });
                db.Classes.Add(new Classes { ClasseName = "REAL-101", Capacity = 20, TypeOfClasse = "Salle de cours", EmployeeCode = admin! });
                db.Courses.Add(new Courses
                {
                    Sigle = "REAL1001",
                    FullName = "Cours réel",
                    Credits = 3,
                    Price = 300,
                    Winter = 1,
                    EmployeeCode = admin!,
                    ProgramTitle = "REAL-PRG"
                });
                db.ClassesCourses.Add(new ClassesCourses
                {
                    ClasseName = "REAL-101",
                    CourseSigle = "REAL1001",
                    Jours = "Lundi",
                    StartTime = "13:00",
                    EndTime = "16:00",
                    SessionCourse = "Hiver",
                    YearCourse = "2027",
                    EmployeeCode = admin!,
                    TaughtBy = Professor1
                });
                // Une candidature d'un étudiant démo dans un vrai programme : retirée (elle salirait la liste du vrai admin)
                db.UserProgramEnrollments.Add(new UserProgramEnrollment
                {
                    PermanentCode = Student2,
                    Title = "REAL-PRG",
                    Status = ApplicationStatus.Pending,
                    AppliedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }

            Reset(connectionString, December15);

            await using (var db = PostgresFixture.NewContext(connectionString))
            {
                (await db.Programs.AnyAsync(p => p.Title == "REAL-PRG")).Should().BeTrue();
                (await db.Classes.AnyAsync(c => c.ClasseName == "REAL-101")).Should().BeTrue();
                (await db.ClassesCourses.CountAsync(cc => cc.CourseSigle == "REAL1001")).Should().Be(1);
                (await db.UserProgramEnrollments.AnyAsync(e => e.PermanentCode == Student2 && e.Title == "REAL-PRG")).Should().BeFalse();
            }
        }

        // En juin, la démo occupe Hiver, Été et Automne 2026 ; le vrai admin prend alors en Hiver 2027 le professeur démo
        // et une salle démo sur des créneaux que la démo voudra en décembre. La remise à zéro de décembre s'adapte.
        [Fact]
        public async Task Reset_WhenRealSeancesTookDemoSlots_KeepsThemAndAdapts()
        {
            var connectionString = await SeededDatabase("demo_taken_slots");
            Reset(connectionString, new DateTimeOffset(2026, 6, 15, 16, 0, 0, TimeSpan.Zero));

            await using (var db = PostgresFixture.NewContext(connectionString))
            {
                var admin = await db.Employees.Select(e => e.Code).FirstAsync();
                db.Programs.Add(new Programs
                {
                    Title = "REAL-PRG2",
                    ProgramName = "Programme réel",
                    Descriptions = "Réel",
                    Grade = Grade.Bachelor,
                    Department = "Informatique",
                    Faculty = "Sciences",
                    EmployeeCode = admin!
                });
                db.Courses.Add(new Courses
                {
                    Sigle = "REAL2001",
                    FullName = "Cours réel",
                    Credits = 3,
                    Price = 300,
                    Winter = 1,
                    EmployeeCode = admin!,
                    ProgramTitle = "REAL-PRG2"
                });
                db.Classes.Add(new Classes { ClasseName = "REAL-102", Capacity = 20, TypeOfClasse = "Salle de cours", EmployeeCode = admin! });

                // Le professeur démo, au créneau de DEMO3001 (mardi 9 h), dans une vraie salle
                db.ClassesCourses.Add(new ClassesCourses
                {
                    ClasseName = "REAL-102",
                    CourseSigle = "REAL2001",
                    Jours = "Mardi",
                    StartTime = "09:00",
                    EndTime = "12:00",
                    SessionCourse = "Hiver",
                    YearCourse = "2027",
                    EmployeeCode = admin!,
                    TaughtBy = Professor1
                });
                // Une salle démo, au créneau de DEMO3003 (jeudi 13 h), sans professeur
                db.ClassesCourses.Add(new ClassesCourses
                {
                    ClasseName = "DEMO-B202",
                    CourseSigle = "REAL2001",
                    Jours = "Jeudi",
                    StartTime = "13:00",
                    EndTime = "16:00",
                    SessionCourse = "Hiver",
                    YearCourse = "2027",
                    EmployeeCode = admin!
                });
                await db.SaveChangesAsync();
            }

            var report = Reset(connectionString, December15);

            report.Seances.Should().Be(8, because: "DEMO3003 saute : sa salle est prise");
            await using (var db = PostgresFixture.NewContext(connectionString))
            {
                (await db.ClassesCourses.CountAsync(cc => cc.CourseSigle == "REAL2001")).Should().Be(2);
                (await db.ClassesCourses.AnyAsync(cc => cc.CourseSigle == "DEMO3003")).Should().BeFalse();
                (await db.ClassesCourses.SingleAsync(cc => cc.CourseSigle == "DEMO3001")).TaughtBy.Should().BeNull();
                (await db.ClassesCourses.SingleAsync(cc => cc.CourseSigle == "DEMO3002")).TaughtBy.Should().Be(Professor1);
            }
        }

        // La démo se reconstruit chaque nuit, toute l'année : aucune date ne casse un index unique ni le calcul des sessions
        [Fact]
        public async Task Reset_EveryMonthOfTheYear_KeepsAPreviousACurrentAndANextSession()
        {
            var connectionString = await SeededDatabase("demo_calendar");
            var dates = Enumerable.Range(0, 13).Select(m => new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero).AddMonths(m))
                .Append(new DateTimeOffset(2027, 9, 3, 15, 0, 0, TimeSpan.Zero))     // aucune session suivante encore ouverte
                .Append(new DateTimeOffset(2027, 12, 25, 15, 0, 0, TimeSpan.Zero));  // entre deux sessions

            foreach (var now in dates)
            {
                var report = Reset(connectionString, now);
                var today = DateOnly.FromDateTime(now.UtcDateTime);

                report.Seances.Should().Be(9, because: now.ToString("O"));
                report.Sessions.Current.Start.Should().BeOnOrBefore(today);
                report.Sessions.Next.Start.Should().BeAfter(today);
                report.Sessions.Previous.End.Should().BeBefore(report.Sessions.Current.Start);

                await using var db = PostgresFixture.NewContext(connectionString);
                (await db.UserCourses.CountAsync(uc => uc.PermanentCode == Student1)).Should().Be(7, because: now.ToString("O"));
                (await db.Bills.CountAsync(b => b.PermanentCode == Student1)).Should().Be(3);
            }
        }
    }
}
