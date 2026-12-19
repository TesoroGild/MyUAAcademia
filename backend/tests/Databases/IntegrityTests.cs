using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Repository;
using Npgsql;
using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace databases
{
    // Écritures en plusieurs étapes : tout ou rien, prouvé sur la vraie base. Une panne est simulée par un trigger
    // PostgreSQL qui refuse une écriture précise, au milieu de l'opération.
    [Collection(PostgresCollection.Name)]
    public class IntegrityTests(PostgresFixture postgres)
    {
        private const string Admin = "DEMO-ADM-001", Program = "DEMO-INF";
        private const string AdminPassword = "Integrity-Admin-Password-2026!";

        // Trigger qui fait échouer toute écriture d'une table (ou seulement certaines lignes, avec when)
        private static string FailingTrigger(string table, string when = "true") => $"""
            CREATE OR REPLACE FUNCTION simulated_failure() RETURNS trigger AS $$
            BEGIN RAISE EXCEPTION 'panne simulée'; END $$ LANGUAGE plpgsql;
            CREATE TRIGGER simulated_failure BEFORE INSERT OR UPDATE ON {table}
                FOR EACH ROW WHEN ({when}) EXECUTE FUNCTION simulated_failure();
            """;

        private static StringContent EmployeeBody() => new(
            "{\"birthDay\":\"1985-09-02\",\"email\":\"marie@example.com\",\"empStatus\":\"WorkPermit\","
            + "\"firstName\":\"Marie\",\"lastName\":\"Integrite\",\"nas\":123456789,\"phoneNumber\":\"+15145550123\",\"sexe\":\"F\","
            + "\"streetAddress\":\"1234 rue des Erables\",\"nationality\":\"Francaise\",\"contractCode\":\"DEMO-CTR-PRO\",\"jobTitle\":\"Professeure\","
            + "\"realEndDate\":\"2027-12-31\",\"realSalary\":\"60000\",\"realStartingDate\":\"2027-01-05\"}",
            Encoding.UTF8, "application/json");

        // Le contrat initial ne s'enregistre pas : l'employé ne doit pas rester en base sans contrat
        [Fact]
        public async Task CreateEmployee_WhenTheInitialContractFails_KeepsNothing_AndTheRetryWorks()
        {
            var connectionString = new NpgsqlConnectionStringBuilder(postgres.ConnectionString) { Database = "integrity_employee" }.ToString();
            using var api = new RealApiFactory(connectionString, migrateOnStartup: true, settings: new Dictionary<string, string>
            {
                [E2EAccounts.EnabledKey] = "true",
                [E2EAccounts.PasswordKey] = AdminPassword
            });
            var client = api.CreateBrowserLikeClient();
            var login = await client.PostAsJsonAsync("/api/Auth/login", new { code = E2EAccounts.AdminCode, pwd = AdminPassword });
            login.StatusCode.Should().Be(HttpStatusCode.OK, because: await login.Content.ReadAsStringAsync());

            await using (var db = PostgresFixture.NewContext(connectionString))
                await db.Database.ExecuteSqlRawAsync(FailingTrigger("employees_contracts"));

            var failed = await client.PostAsync("/api/Employee/employee", EmployeeBody());

            failed.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            await using (var db = PostgresFixture.NewContext(connectionString))
            {
                (await db.Employees.AnyAsync(e => e.LastName == "Integrite")).Should().BeFalse(because: "l'employé sans contrat est annulé");
                await db.Database.ExecuteSqlRawAsync("DROP TRIGGER simulated_failure ON employees_contracts");
            }

            // Sans la transaction, ce second essai finissait en 409 « L'employé existe déjà »
            var retried = await client.PostAsync("/api/Employee/employee", EmployeeBody());

            retried.StatusCode.Should().Be(HttpStatusCode.OK, because: await retried.Content.ReadAsStringAsync());
            var code = (await retried.Content.ReadAsStringAsync()).Trim('"');   // texte brut ou chaîne JSON selon le formateur
            await using (var db = PostgresFixture.NewContext(connectionString))
                (await db.EmployeesContracts.CountAsync(ec => ec.EmpCode == code)).Should().Be(1);
        }

        private static void AddCourseWithTwoStudents(MyUAAcademiaB.Data.DataContext db, string sigle)
        {
            db.Courses.Add(new Courses { Sigle = sigle, FullName = "Cours de test", Credits = 3, Price = 500, EmployeeCode = Admin, ProgramTitle = Program });
            db.Bulletins.Add(new Bulletins { PermanentCode = "DEMO-STU-001", Sigle = sigle });
            db.Bulletins.Add(new Bulletins { PermanentCode = "DEMO-STU-002", Sigle = sigle });
        }

        [Fact]
        public async Task UpdateBulletins_SavesTheWholeBatch()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            AddCourseWithTwoStudents(db, "TST2001");
            await db.SaveChangesAsync();

            var saved = await new BulletinRepository(db).UpdateBulletins(
            [
                new Bulletins { PermanentCode = "DEMO-STU-001", Sigle = "TST2001", Grade = 88, Mention = Mention.AMinus },
                new Bulletins { PermanentCode = "DEMO-STU-002", Sigle = "TST2001", Grade = 71, Mention = Mention.C }
            ]);

            saved.Should().Be(2);
            db.ChangeTracker.Clear();
            (await db.Bulletins.Where(b => b.Sigle == "TST2001").Select(b => b.Grade).ToListAsync())
                .Should().BeEquivalentTo(new double?[] { 88, 71 });
        }

        // La seconde note est refusée par la base : la première ne doit pas rester enregistrée
        [Fact]
        public async Task UpdateBulletins_WhenOneRowFails_SavesNoGrade()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            AddCourseWithTwoStudents(db, "TST2002");
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlRawAsync(FailingTrigger("bulletins", "NEW.permanent_code = 'DEMO-STU-002' AND NEW.grade IS NOT NULL"));

            var update = () => new BulletinRepository(db).UpdateBulletins(
            [
                new Bulletins { PermanentCode = "DEMO-STU-001", Sigle = "TST2002", Grade = 88, Mention = Mention.AMinus },
                new Bulletins { PermanentCode = "DEMO-STU-002", Sigle = "TST2002", Grade = 71, Mention = Mention.C }
            ]);

            await update.Should().ThrowAsync<DbUpdateException>();
            (await db.Bulletins.AsNoTracking().Where(b => b.Sigle == "TST2002").Select(b => b.Grade).ToListAsync())
                .Should().OnlyContain(g => g == null);
        }

        // Une salle utilisée par des séances garde ses séances quand on la renomme (la clé change)
        [Fact]
        public async Task UpdateClasse_Rename_MovesItsSessions_AndKeepsTheCreator()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            db.Classes.Add(new Classes { ClasseName = "T-OLD", Capacity = 30, TypeOfClasse = "Salle de cours", EmployeeCode = Admin });
            db.Courses.Add(new Courses { Sigle = "TST2003", FullName = "Cours de test", Credits = 3, Price = 500, EmployeeCode = Admin, ProgramTitle = Program });
            db.ClassesCourses.Add(new ClassesCourses
            {
                ClasseName = "T-OLD",
                CourseSigle = "TST2003",
                Jours = "Mardi",
                StartTime = "08:30",
                EndTime = "11:30",
                SessionCourse = "Automne",
                YearCourse = "2031",
                EmployeeCode = Admin
            });
            await db.SaveChangesAsync();

            var updated = await new ClasseRepository(db).UpdateClasse("T-OLD", "T-NEW", 45, "Laboratoire informatique");

            updated.ClasseName.Should().Be("T-NEW");
            db.ChangeTracker.Clear();
            (await db.Classes.AnyAsync(c => c.ClasseName == "T-OLD")).Should().BeFalse();
            var room = await db.Classes.SingleAsync(c => c.ClasseName == "T-NEW");
            room.Capacity.Should().Be(45);
            room.TypeOfClasse.Should().Be("Laboratoire informatique");
            room.EmployeeCode.Should().Be(Admin);
            (await db.ClassesCourses.CountAsync(cc => cc.ClasseName == "T-NEW" && cc.CourseSigle == "TST2003")).Should().Be(1);
        }

        [Fact]
        public async Task UpdateClasse_SameName_UpdatesCapacityAndType()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            db.Classes.Add(new Classes { ClasseName = "T-SAME", Capacity = 30, TypeOfClasse = "Salle de cours", EmployeeCode = Admin });
            await db.SaveChangesAsync();

            await new ClasseRepository(db).UpdateClasse("T-SAME", null, 12, null);

            db.ChangeTracker.Clear();
            var room = await db.Classes.SingleAsync(c => c.ClasseName == "T-SAME");
            room.Capacity.Should().Be(12);
            room.TypeOfClasse.Should().Be("Salle de cours", because: "un champ absent n'est pas modifié");
        }
    }
}
