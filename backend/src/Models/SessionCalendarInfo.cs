namespace MyUAAcademiaB.Models
{
    // Une session (nom + année) et ses dates, toutes incluses
    public record SessionCalendarInfo(
        string Session, int Year,
        DateOnly Start, DateOnly End,
        DateOnly OpensAt, DateOnly ModificationDeadline, DateOnly WithdrawalDeadline)
    {
        public string Label => $"{Session} {Year}";
    }
}