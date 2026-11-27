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
    }
}
