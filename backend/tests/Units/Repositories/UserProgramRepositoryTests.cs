using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Repository;

namespace units.Repositories
{
    public class UserProgramRepositoryTests
    {
        private static DataContext NewContext() => new(new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        [Fact]
        public void GetStudentsInTheProgram_ReturnsOnlyEnrolled()
        {
            using var ctx = NewContext();
            ctx.UserProgramEnrollments.AddRange(
                new UserProgramEnrollment { PermanentCode = "A", Title = "P", Status = ApplicationStatus.Enrolled },
                new UserProgramEnrollment { PermanentCode = "B", Title = "P", Status = ApplicationStatus.Pending },
                new UserProgramEnrollment { PermanentCode = "C", Title = "P", Status = ApplicationStatus.Refused });
            ctx.SaveChanges();

            new UserProgramRepository(ctx).GetStudentsInTheProgram("P")
                .Should().BeEquivalentTo(new[] { "A" });
        }

        private static Programs Program(string title, string faculty, string department, Grade grade) => new()
        {
            Title = title,
            ProgramName = "Programme " + title,
            Descriptions = "d",
            Faculty = faculty,
            Department = department,
            Grade = grade,
            EmployeeCode = "EMP-1"
        };

        [Fact]
        public void GetStudentProgramSummaries_GroupsByStudent_EnrolledFirst_WithFacultyAndDepartment()
        {
            using var ctx = NewContext();
            ctx.Programs.AddRange(
                Program("BAC-INF", "Sciences", "Informatique", Grade.Bachelor),
                Program("CERT-ART", "Arts", "Histoire", Grade.Certificate));
            ctx.UserProgramEnrollments.AddRange(
                new UserProgramEnrollment { PermanentCode = "A", Title = "CERT-ART", Status = ApplicationStatus.Refused, AppliedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new UserProgramEnrollment { PermanentCode = "A", Title = "BAC-INF", Status = ApplicationStatus.Enrolled, AppliedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc) },
                new UserProgramEnrollment { PermanentCode = "B", Title = "BAC-INF", Status = ApplicationStatus.Pending, AppliedAt = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc) });
            ctx.SaveChanges();

            var result = new UserProgramRepository(ctx).GetStudentProgramSummaries();

            result["A"].Select(p => p.Title).Should().Equal("BAC-INF", "CERT-ART");
            result["A"][0].Should().BeEquivalentTo(new { Faculty = "Sciences", Department = "Informatique", Grade = (Grade?)Grade.Bachelor, Status = ApplicationStatus.Enrolled });
            result["A"][1].Should().BeEquivalentTo(new { Faculty = "Arts", Status = ApplicationStatus.Refused });
            result["B"].Should().ContainSingle();
            result.Should().NotContainKey("C");
        }
    }
}
