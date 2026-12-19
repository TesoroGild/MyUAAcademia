using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Repository
{
    public class ClasseRepository : IClasseInterface
    {
        private readonly DataContext _context;
        public ClasseRepository(DataContext context)
        {
            _context = context;
        }

        /*BOOL*/
        public bool ClasseExists(string classeName)
        {
            return _context.Classes.Any(cl => cl.ClasseName == classeName);
        }

        /*CREATE*/
        public Classes CreateClasse(Classes classe)
        {
            _context.Add(classe);
            _context.SaveChanges();
            return classe;
        }

        /*READ*/
        public ICollection<Classes> GetClasses()
        {
            return _context.Classes.OrderBy(cl => cl.ClasseName).ToList();
        }

        /*UPDATE*/
        // Le nom est la clé de la salle, référencée par les séances : EF ne modifie pas une clé. Renommer = créer
        // la salle sous son nouveau nom, y déplacer les séances, supprimer l'ancienne ; tout ou rien.
        // Le créateur de la salle ne change pas.
        public async Task<Classes> UpdateClasse(string classeName, string? newClasseName, int? capacity, string? typeOfClasse)
        {
            var room = await _context.Classes.SingleAsync(c => c.ClasseName == classeName);
            if (capacity != null) room.Capacity = capacity;
            if (!string.IsNullOrWhiteSpace(typeOfClasse)) room.TypeOfClasse = typeOfClasse;

            if (string.IsNullOrWhiteSpace(newClasseName) || newClasseName == classeName)
            {
                await _context.SaveChangesAsync();
                return room;
            }

            // Une transaction déjà ouverte par l'appelant suffit
            await using var transaction = _context.Database.CurrentTransaction == null
                ? await _context.Database.BeginTransactionAsync()
                : null;

            var renamed = new Classes
            {
                ClasseName = newClasseName,
                Capacity = room.Capacity,
                TypeOfClasse = room.TypeOfClasse,
                EmployeeCode = room.EmployeeCode
            };
            _context.Classes.Add(renamed);
            await _context.SaveChangesAsync();

            await _context.ClassesCourses
                .Where(cc => cc.ClasseName == classeName)
                .ExecuteUpdateAsync(set => set.SetProperty(cc => cc.ClasseName, newClasseName));

            // En SQL direct, comme le déplacement : le suivi d'EF croit encore les séances rattachées à l'ancienne salle
            await _context.Classes.Where(c => c.ClasseName == classeName).ExecuteDeleteAsync();
            _context.Entry(room).State = EntityState.Detached;

            if (transaction != null) await transaction.CommitAsync();
            return renamed;
        }

        /*DELETE*/
    }
}
