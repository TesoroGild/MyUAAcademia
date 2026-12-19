using FluentAssertions;
using MyUAAcademiaB.Data;

namespace units.Data
{
    public class StartupDatabaseTests
    {
        [Theory]
        // Testing : rien, sauf la CI full-stack qui demande tout
        [InlineData(true, null, false, false)]
        [InlineData(true, false, false, false)]
        [InlineData(true, true, true, true)]
        // Ailleurs : tout par défaut ; sans migrations quand le pipeline les a appliquées (Render)
        [InlineData(false, null, true, true)]
        [InlineData(false, true, true, true)]
        [InlineData(false, false, true, false)]
        public void For_DecidesWhatTheStartupDoes(bool isTesting, bool? migrateOnStartup, bool prepare, bool migrate)
        {
            StartupDatabase.For(isTesting, migrateOnStartup).Should().Be(new StartupDatabase.Plan(prepare, migrate));
        }
    }
}
