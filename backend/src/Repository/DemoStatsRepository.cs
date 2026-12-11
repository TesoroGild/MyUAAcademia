using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Repository
{
    public class DemoStatsRepository(DataContext context) : IDemoStatsInterface
    {
        private readonly DataContext _context = context;

        // Compteur de visite : deux premières connexions simultanées du jour peuvent en perdre une (clé en double), c'est accepté
        public void RecordLogin(DateOnly day, string role)
        {
            var row = _context.DemoLoginDailies.FirstOrDefault(d => d.Day == day && d.Role == role);
            if (row == null)
                _context.DemoLoginDailies.Add(new DemoLoginDaily { Day = day, Role = role, Count = 1 });
            else
                row.Count++;

            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // Ligne du jour créée entre-temps par une autre requête : on n'insiste pas
            }
        }

        public ICollection<DemoLoginDaily> GetSince(DateOnly from) =>
            _context.DemoLoginDailies.AsNoTracking()
                .Where(d => d.Day >= from)
                .OrderBy(d => d.Day).ThenBy(d => d.Role)
                .ToList();
    }
}
