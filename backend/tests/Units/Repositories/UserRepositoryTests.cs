using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Repository;

namespace units.Repositories
{
    public class UserRepositoryTests
    {
        private static DataContext NewContext() => new(new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private static Users Student(string code, string email) => new()
        {
            PermanentCode = code,
            FirstName = "Wei",
            LastName = "Chen",
            BirthDay = new DateOnly(2001, 4, 17),
            Sexe = 'M',
            Nationality = "Canadienne",
            LegalStatus = LegalStatus.Citizen,
            PersonalEmail = "wei@example.com",
            PhoneNumber = "+15145550123",
            ProfessionalEmail = email,
            Pwd = "hash",
            StreetAddress = "1 rue A",
            UserRole = UserRole.Student
        };

        private static Employees Employee(string code, string email) => new()
        {
            Code = code,
            FirstName = "Marie",
            LastName = "Dupont",
            Nationality = "Française",
            PersonalEmail = "marie@example.com",
            PhoneNumber = "+15145550124",
            ProfessionalEmail = email,
            Pwd = "hash",
            StreetAddress = "2 rue B",
            UserRole = UserRole.Professor
        };

        // Portée d'un compte démo : tous les codes doivent désigner des étudiants démo
        [Fact]
        public void AreDemoStudents_TrueOnlyWhenEveryCodeIsADemoStudent_IgnoringCase()
        {
            using var ctx = NewContext();
            var demo = Student("DEMO-STU-001", "demo@myua.ca");
            demo.IsDemo = true;
            ctx.Users.AddRange(demo, Student("STU-1", "wei.chen@myua.ca"));
            ctx.SaveChanges();

            var repo = new UserRepository(ctx, null!);

            repo.AreDemoStudents(["demo-stu-001"]).Should().BeTrue();
            repo.AreDemoStudents(["DEMO-STU-001", "STU-1"]).Should().BeFalse();   // un vrai étudiant dans le lot
            repo.AreDemoStudents(["INCONNU"]).Should().BeFalse();
            repo.AreDemoStudents(["DEMO-STU-001", "DEMO-STU-001", null, " "]).Should().BeTrue();
        }

        // L'unicité vaut pour les deux tables : un étudiant et un employé ne partagent jamais une adresse
        [Fact]
        public void ProfessionalEmailExists_ChecksStudentsAndEmployees_IgnoringCase()
        {
            using var ctx = NewContext();
            ctx.Users.Add(Student("STU-1", "wei.chen@myua.ca"));
            ctx.Employees.Add(Employee("EMP-1", "marie.dupont@myua.ca"));
            ctx.SaveChanges();

            var repo = new UserRepository(ctx, null!);

            repo.ProfessionalEmailExists("Wei.Chen@myua.ca").Should().BeTrue();
            repo.ProfessionalEmailExists("marie.dupont@myua.ca").Should().BeTrue();
            repo.ProfessionalEmailExists("wei.chen2@myua.ca").Should().BeFalse();
        }

        [Fact]
        public void UpdateStudentProfile_AppliesIdentityAndNewEmail_KeepsCodeAndPassword()
        {
            using var ctx = NewContext();
            ctx.Users.Add(Student("STU-1", "wei.chen@myua.ca"));
            ctx.SaveChanges();

            var updated = new UserRepository(ctx, null!).UpdateStudentProfile(new SStudentEltToUpdate
            {
                PermanentCode = "STU-1",
                LastName = " Chan ",
                BirthDay = new DateOnly(2001, 4, 18),
                LegalStatus = LegalStatus.PermanentResident,
                StreetAddress = "3 rue C",
                NewProfessionalEmail = "wei.chan@myua.ca"
            });

            updated.LastName.Should().Be("Chan");
            updated.FirstName.Should().Be("Wei");                 // non envoyé : inchangé
            updated.BirthDay.Should().Be(new DateOnly(2001, 4, 18));
            updated.LegalStatus.Should().Be(LegalStatus.PermanentResident);
            updated.StreetAddress.Should().Be("3 rue C");
            updated.ProfessionalEmail.Should().Be("wei.chan@myua.ca");
            updated.PermanentCode.Should().Be("STU-1");
            updated.Pwd.Should().Be("hash");
        }
    }
}
