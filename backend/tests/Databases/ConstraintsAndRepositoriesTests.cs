using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Repository;

namespace databases
{
    // Contraintes du schéma et repositories sur la vraie base : ce que la base en mémoire ne vérifie pas
    // (index uniques, clés étrangères, SQL réellement généré). Chaque test travaille dans une transaction annulée.
    [Collection(PostgresCollection.Name)]
    public class ConstraintsAndRepositoriesTests(PostgresFixture postgres)
    {
        private const string Admin = "DEMO-ADM-001", Professor = "DEMO-PRO-001", Student = "DEMO-STU-001";
        private const string Program = "DEMO-INF";   // programme créé par le seed

        // Une salle et un cours propres au test, pour ne dépendre d'aucune autre donnée
        private static void AddRoomAndCourse(MyUAAcademiaB.Data.DataContext db, string room, string sigle)
        {
            db.Classes.Add(new Classes { ClasseName = room, Capacity = 30, TypeOfClasse = "Cours", EmployeeCode = Admin });
            db.Courses.Add(new Courses { Sigle = sigle, FullName = "Cours de test", Credits = 3, Price = 500, EmployeeCode = Admin, ProgramTitle = Program });
        }

        private static ClassesCourses Session(string room, string sigle, string? professor = null) => new()
        {
            ClasseName = room,
            CourseSigle = sigle,
            Jours = "Lundi",
            StartTime = "08:30",
            EndTime = "11:30",
            SessionCourse = "Automne",
            YearCourse = "2031",
            EmployeeCode = Admin,
            TaughtBy = professor
        };

        [Fact]
        public async Task TwoSessions_SameRoomAndSlot_AreRefusedByTheDatabase()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            AddRoomAndCourse(db, "T-ROOM-1", "TST1001");
            db.ClassesCourses.Add(Session("T-ROOM-1", "TST1001"));
            await db.SaveChangesAsync();

            db.ClassesCourses.Add(Session("T-ROOM-1", "TST1001"));

            await db.Invoking(d => d.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
        }

        [Fact]
        public async Task SameProfessor_TwoRoomsSameSlot_IsRefusedByTheDatabase()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            AddRoomAndCourse(db, "T-ROOM-2", "TST1002");
            db.Classes.Add(new Classes { ClasseName = "T-ROOM-3", Capacity = 30, TypeOfClasse = "Cours", EmployeeCode = Admin });
            db.ClassesCourses.Add(Session("T-ROOM-2", "TST1002", Professor));
            await db.SaveChangesAsync();

            db.ClassesCourses.Add(Session("T-ROOM-3", "TST1002", Professor));

            await db.Invoking(d => d.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
        }

        private static Bills Bill(string year) => new()
        {
            PermanentCode = Student,
            SessionStudy = "Automne",
            YearStudy = year,
            DateOfIssue = DateTime.UtcNow,
            DeadLine = DateTime.UtcNow.AddMonths(1),
            Amount = 1000,
            AmountPaid = 0
        };

        // Même règle que le test unitaire, mais avec le SQL réellement envoyé à PostgreSQL
        [Fact]
        public async Task PayTheBill_PaysOnlyTheRequestedYear()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            db.Bills.AddRange(Bill("2031"), Bill("2032"));
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var modified = await new BillRepository(db).PayTheBill(new BillToUpdateDto
            {
                PermanentCode = Student,
                SessionStudy = "Automne",
                YearStudy = "2032",
                AmountPaid = 1000
            });

            modified.Should().Be(1);
            db.ChangeTracker.Clear();
            var bills = await db.Bills.AsNoTracking().Where(b => b.PermanentCode == Student && b.SessionStudy == "Automne"
                && (b.YearStudy == "2031" || b.YearStudy == "2032")).ToListAsync();
            bills.Single(b => b.YearStudy == "2032").DateOfPaiement.Should().NotBeNull();
            bills.Single(b => b.YearStudy == "2031").AmountPaid.Should().Be(0);
        }

        [Fact]
        public async Task UpdateBill_AmountZero_ReallyDeletesTheRow()
        {
            await using var db = postgres.NewContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            db.Bills.Add(Bill("2033"));
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var zero = Bill("2033");
            zero.Amount = 0;
            new BillRepository(db).UpdateBill(zero).Should().Be(0);

            (await db.Database.SqlQuery<int>($"SELECT COUNT(*)::int AS \"Value\" FROM bills WHERE year_study = '2033'").SingleAsync())
                .Should().Be(0);
        }
    }
}
