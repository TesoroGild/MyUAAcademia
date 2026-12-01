namespace MyUAAcademiaB.Helper
{
    public class SessionsOptions
    {
        public const string SectionName = "Sessions";

        public string TimeZone { get; set; } = "America/Toronto";
        public int RegistrationOpensMonthsBefore { get; set; } = 4;
        public int ModificationDeadlineDays { get; set; } = 14;
        public double WithdrawalDeadlineRatio { get; set; } = 0.6;

        public List<SessionDefinition> Definitions { get; set; } = [];

        public static SessionsOptions Quebec() => new()
        {
            Definitions =
            [
                new() { Name = "Hiver",   StartMonth = 1, StartDay = 5, EndMonth = 4,  EndDay = 27 },
                new() { Name = "Été",     StartMonth = 5, StartDay = 2, EndMonth = 8,  EndDay = 15 },
                new() { Name = "Automne", StartMonth = 9, StartDay = 2, EndMonth = 12, EndDay = 20 }
            ]
        };
    }

    public class SessionDefinition
    {
        public string Name { get; set; } = "";
        public int StartMonth { get; set; }
        public int StartDay { get; set; }
        public int EndMonth { get; set; }
        public int EndDay { get; set; }
    }
}