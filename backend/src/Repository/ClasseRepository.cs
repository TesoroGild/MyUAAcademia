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
        public Classes UpdateClasse(Classes classe)
        {
            _context.Classes.Update(classe);
            _context.SaveChanges();
            return classe;
        }

        /*DELETE*/
    }
}
