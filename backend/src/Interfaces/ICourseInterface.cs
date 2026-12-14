using Microsoft.AspNetCore.Http.HttpResults;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface ICourseInterface
    {
        bool CourseExists(string sigle);

        /*CREATE*/
        Courses CreateCourse(Courses course);

        /*READ*/
        ICollection<Courses> GetCourses();
        ICollection<Courses> GetProgramCourses(string programTitle);
        ICollection<Courses> GetProgramCoursesByProgram(List<string> programsTitles);
        ICollection<Courses> GetProgramCoursesBySigle(List<string> coursesSigles);
        ICollection<Course1> GetSigleName(ICollection<string> coursesIds);
        ICollection<Courses> GetSessionCoursePrice(UserSessionInfos userSessionInfos);

        /*UPDATE*/

        /*DELETE*/
    }
}
