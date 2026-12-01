using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;

namespace integrations.Configuration
{
    public class SessionsConfigurationTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
    {
        [Fact]
        public void SessionCalendar_IsRegistered_AndReadsTheSessionsSectionOfAppSettings()
        {
            using var scope = factory.Services.CreateScope();

            scope.ServiceProvider.GetRequiredService<IOptions<SessionsOptions>>().Value.Definitions.Should().HaveCount(3);
            var winter = scope.ServiceProvider.GetRequiredService<ISessionCalendar>().Find("Hiver", 2027);
            winter.Should().NotBeNull();
            winter!.WithdrawalDeadline.Should().Be(new DateOnly(2027, 3, 13));
        }
    }
}