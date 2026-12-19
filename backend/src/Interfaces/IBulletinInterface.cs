using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;
using static System.Net.Mime.MediaTypeNames;

namespace MyUAAcademiaB.Interfaces
{
    public interface IBulletinInterface
    {
        bool BulletinExists(string permanentCode);
        bool CourseExists(string permanentCode, string courseId);

        /*CREATE*/
        int CreateBulletin(Bulletins bulletinToCreate);
        //Task<int> CreateBulletin(BulletinDto bulletinTocreate);

        /*READ*/
        ICollection<Bulletins> GetBulletins();
        ICollection<Bulletins> GetStudentBulletin(string permanentCode);
        ICollection<Bulletins> GetStudentsCourseBulletin(ICollection<string> test, ICollection<string> permanentCodes);
        Mention? GetCourseMention(SchoolReportKeysDto schoolReportKeys);

        /*UPDATE*/
        // Un seul enregistrement pour tout le lot : toutes les notes, ou aucune
        Task<int> UpdateBulletins(IEnumerable<Bulletins> bulletinsToUpdate);

        /*DELETE*/
        Task<int> RemoveCourseTranscript(Bulletins courseToDrop);
    }
}
