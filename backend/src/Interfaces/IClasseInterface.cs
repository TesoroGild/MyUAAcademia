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
        Classes UpdateClasse(Classes classe);

        /*DELETE*/
    }
}
