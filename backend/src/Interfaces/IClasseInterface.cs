using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IClasseInterface
    {
        bool ClasseExists(string classeName);

        /*CREATE*/
        Classes CreateClasse(Classes classe);

        /*READ*/
        ICollection<Classes> GetClasses();

        /*UPDATE*/
        // Capacité et type (null = inchangé) ; un nouveau nom renomme la salle et déplace ses séances
        Task<Classes> UpdateClasse(string classeName, string? newClasseName, int? capacity, string? typeOfClasse);

        /*DELETE*/
    }
}
