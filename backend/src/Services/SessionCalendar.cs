using Microsoft.Extensions.Options;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Services
{
    public class SessionCalendar : ISessionCalendar
    {
        private readonly SessionsOptions _options;
        private readonly TimeProvider _clock;
        private readonly TimeZoneInfo _zone;
        private readonly List<SessionDefinition> _definitions;

        public SessionCalendar(IOptions<SessionsOptions> options, TimeProvider clock)
        {
            _options = options.Value;
            _clock = clock;
            _zone = TimeZoneInfo.FindSystemTimeZoneById(_options.TimeZone);
            _definitions = _options.Definitions.Count > 0 ? _options.Definitions : SessionsOptions.Quebec().Definitions;
        }

        public SessionCalendarInfo? Find(string session, int year)
        {
            if (year < 1 || year > 9998) return null;

            var def = _definitions.FirstOrDefault(d =>
                string.Equals(d.Name, session?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (def is null) return null;

            var start = new DateOnly(year, def.StartMonth, def.StartDay);
            var end = new DateOnly(year, def.EndMonth, def.EndDay);

            // Math.round du front arrondit 0,5 vers le haut ; l'arrondi par défaut de C# est différent
            var withdrawalOffset = (int)Math.Round(
                (end.DayNumber - start.DayNumber) * _options.WithdrawalDeadlineRatio,
                MidpointRounding.AwayFromZero);

            return new SessionCalendarInfo(
                def.Name, year, start, end,
                OpensAt: start.AddMonths(-_options.RegistrationOpensMonthsBefore),
                ModificationDeadline: start.AddDays(_options.ModificationDeadlineDays),
                WithdrawalDeadline: start.AddDays(withdrawalOffset));
        }

        public SessionCalendarInfo? Find(string session, string year) =>
            int.TryParse(year?.Trim(), out var y) ? Find(session, y) : null;

        public SessionPhase GetPhase(SessionCalendarInfo c, DateOnly day) =>
            day < c.OpensAt ? SessionPhase.NotOpen
            : day <= c.ModificationDeadline ? SessionPhase.Registration
            : day <= c.WithdrawalDeadline ? SessionPhase.Withdrawal
            : day <= c.End ? SessionPhase.Locked
            : SessionPhase.Finished;

        public DateOnly Today() =>
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), _zone).DateTime);

        public SessionPhase GetPhaseToday(SessionCalendarInfo c) => GetPhase(c, Today());
    }
}