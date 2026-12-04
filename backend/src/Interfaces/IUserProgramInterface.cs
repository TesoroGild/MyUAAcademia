using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IUserProgramInterface
    {
        /*CREATE*/
        UserProgramEnrollment RegisterAStudentToAProgram(UserProgramEnrollment userProgramToRegister);


        /*READ*/
        ICollection<UserProgramEnrollment> GetStudentsRegistered();
        ICollection<string> GetStudentsInTheProgram(string progTitle);
        List<ProgEnrFinDto> GetStudentPrograms(string permanentcode);
        List<UserProgramEnrollment> GetEnrollments(string permanentCode, IEnumerable<string> titles);
        int Save();
        Dictionary<string, ApplicationCountsDto> GetApplicationCounts();
        Dictionary<string, List<StudentProgramSummaryDto>> GetStudentProgramSummaries();
        bool IsDemoStudent(string permanentCode);
        void AddApplications(List<UserProgramEnrollment> applications);


        /*UPDATE*/


        /*DELETE*/
        bool DeleteStudent(string permanentCode);
    }
}
