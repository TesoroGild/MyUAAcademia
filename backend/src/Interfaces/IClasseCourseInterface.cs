using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IClasseCourseInterface
    {
        /*BOOL*/
        bool IsClasseExist(string classeCourseId);

        /*CREATE*/
        ClassesCourses ScheduleACourse(ClassesCourses classesCourses);
        int AddClassesCourses(IEnumerable<ClassesCourses> classesCourses);

        /*READ*/
        ICollection<ClassesCourses> GetClasseCourse();
        ICollection<ClassesCourses> GetClasseCoursesByProgram(string title);
        ICollection<string> GetCoursesSigle(List<int> courseIds);
        ICollection<ClasseCourses1> GetClasseCourseById(ICollection<int> courseIds);
        ICollection<ClassesCourses> GetClasseCourseByProgramSession(ICollection<string> coursesSigle, string session, string year);
        Task<ICollection<ClasseCoursesProgramDto>> GetProfessorCourses(string profCode);
        ICollection<Courses> GetSessionCourses(string sessionStudy, string yearStudy, IEnumerable<string> classeCourseId);
        ICollection<ClassesCourses> GetStudentSessionCourse(UserSessionInfos userSessionInfos);
        ICollection<ClassesCourses> GetClassesCourses(IEnumerable<int> ids);
        ICollection<ClasseCoursesName> GetAvailableClassesCourses(string sessionCourse, string yearCourse, IEnumerable<string> programTitles);
        ICollection<ClassesCourses> GetSessionClassesCourses(string sessionCourse, string yearCourse);

        /*UPDATE*/
        ClassesCourses UpdateACourse(ClassesCourses classesCourses);
        Task<int> AddProfessor(ProfCCoursesIdDto profCourseIds);
    }
}
