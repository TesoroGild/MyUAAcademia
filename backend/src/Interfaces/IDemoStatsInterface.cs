using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IDemoStatsInterface
    {
        void RecordLogin(DateOnly day, string role);
        ICollection<DemoLoginDaily> GetSince(DateOnly from);
    }
}
