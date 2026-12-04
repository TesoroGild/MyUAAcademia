using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface ISessionCalendar
    {
        SessionCalendarInfo? Find(string session, int year);
        SessionCalendarInfo? Find(string session, string year);
        SessionPhase GetPhase(SessionCalendarInfo calendar, DateOnly day);
        DateOnly Today();
        SessionPhase GetPhaseToday(SessionCalendarInfo calendar);
    }
}