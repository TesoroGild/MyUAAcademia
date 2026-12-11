using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Repository;

namespace units.Repositories
{
    public class DemoStatsRepositoryTests
    {
        private static DataContext NewContext() => new(new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private static readonly DateOnly Day = new(2026, 12, 10);

        [Fact]
        public void RecordLogin_SameDayAndRole_Increments_OtherRoleSeparate()
        {
            using var ctx = NewContext();
            var repo = new DemoStatsRepository(ctx);

            repo.RecordLogin(Day, "professor");
            repo.RecordLogin(Day, "professor");
            repo.RecordLogin(Day, "admin");

            ctx.DemoLoginDailies.Single(d => d.Role == "professor").Count.Should().Be(2);
            ctx.DemoLoginDailies.Single(d => d.Role == "admin").Count.Should().Be(1);
        }

        [Fact]
        public void GetSince_KeepsOnlyDaysFromTheGivenDate_InOrder()
        {
            using var ctx = NewContext();
            var repo = new DemoStatsRepository(ctx);
            repo.RecordLogin(Day.AddDays(-40), "student");
            repo.RecordLogin(Day.AddDays(-1), "student");
            repo.RecordLogin(Day, "admin");

            var rows = repo.GetSince(Day.AddDays(-29));

            rows.Select(r => r.Day).Should().Equal(Day.AddDays(-1), Day);
        }
    }
}
