using MyUAAcademiaB.Dto;
using Microsoft.EntityFrameworkCore.Storage;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IUserInterface
    {
        //bool
        bool StudentExists(string permanentCode);
        // Vrai si chaque code désigne un étudiant démo (codes vides ignorés) : portée d'un compte démo
        bool AreDemoStudents(IEnumerable<string?> permanentCodes);
        bool UserExistsV1(string permanentCode, string email);
        // Courriel professionnel déjà attribué, chez les étudiants comme chez les employés
        bool ProfessionalEmailExists(string email);
        // Transaction de la requête : compte, candidatures et fichiers partagent le même DataContext
        Task<IDbContextTransaction> BeginTransactionAsync();

        /*CREATE*/
        Users CreateStudent(Users student);

        /*READ*/
        ICollection<Users> GetStudents();
        ICollection<UserV3Dto> GetStudentsByCodes(ICollection<string> permanentCodes);
        ICollection<Users> GetStudentsV2();
        Users GetUser(string permanentCode);
        Users GetUserForReset(ResetCredentialsDto resetCredentials);
        //ICollection<StudentFiles> GetStudentFiles(string permanentCode);
        ICollection<Users> GetUsers();
        ICollection<Users> GetUsersByName(string userName);

        /*UPDATE*/
        Task<int> UpdatePasswordAsync(ResetPasswordCredentials resetPasswordCredentials);
        Users UpdateStudentProfile(SStudentEltToUpdate eltToUpdate);


        /*DELETE*/
        bool DeleteStudentTest(string permanentCode);

    }
}
