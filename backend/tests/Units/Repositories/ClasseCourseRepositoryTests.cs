using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Repository;

namespace units.Repositories
{
    public class ClasseCourseRepositoryTests
    {
        private static DataContext NewContext() => new(new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private static Courses Course(string sigle, string program) => new()
        {
            Sigle = sigle,
            FullName = $"{sigle} complet",
            Credits = 3,
            Price = 300,
            EmployeeCode = "emp1",
            ProgramTitle = program
        };

        private static ClassesCourses Cc(int id, string sigle, string session, string year) => new()
        {
            Id = id,
            ClasseName = "CS-2050",
            CourseSigle = sigle,
            Jours = "Lundi",
            StartTime = "09:00",
            EndTime = "12:00",
            SessionCourse = session,
            YearCourse = year,
            EmployeeCode = "emp1"
        };

        // Régression : sans l'année, Hiver 2026 et Hiver 2027 étaient confondus
        [Fact]
        public void GetAvailableClassesCourses_FiltersBySessionYearAndProgram()
        {
            using var ctx = NewContext();
            ctx.Courses.AddRange(Course("INF1070", "P"), Course("ECO100", "Q"));
            ctx.ClassesCourses.AddRange(
                Cc(1, "INF1070", "Hiver", "2026"),
                Cc(2, "INF1070", "Hiver", "2027"),
                Cc(3, "ECO100", "Hiver", "2027"),
                Cc(4, "INF1070", "Été", "2027"));
            ctx.SaveChanges();

            var result = new ClasseCourseRepository(ctx).GetAvailableClassesCourses("Hiver", "2027", ["P"]);

            result.Select(r => r.Id).Should().BeEquivalentTo([2]);
            result.Single().FullName.Should().Be("INF1070 complet");
        }
    

        [Fact]
        public void GetClasseCourseByProgramSession_FiltersBySessionAndYear()
        {
            using var ctx = NewContext();
            ctx.ClassesCourses.AddRange(
                Cc(1, "INF1070", "Hiver", "2026"),
                Cc(2, "INF1070", "Hiver", "2027"),
                Cc(3, "ECO100", "Hiver", "2027"),
                Cc(4, "INF1070", "Été", "2027"));
            ctx.SaveChanges();

            var result = new ClasseCourseRepository(ctx).GetClasseCourseByProgramSession(["INF1070"], "Hiver", "2027");

            result.Select(r => r.Id).Should().BeEquivalentTo([2]);
        }
    }
}
