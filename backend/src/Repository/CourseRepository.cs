using MyUAAcademiaB.Data;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Linq;

namespace MyUAAcademiaB.Repository
{
    public class CourseRepository : ICourseInterface
    {
        private readonly DataContext _context;
        public CourseRepository(DataContext context)
        {
            _context = context;
        }

        /*CREATE*/
        public Courses CreateCourse(Courses course)
        {
            _context.Add(course);
            _context.SaveChanges();
            return course;
        }

        /*READ*/
        public bool CourseExists(string sigle)
        {
            return _context.Courses.Any(cl => cl.Sigle == sigle);
        }

        public ICollection<Courses> GetCourses()
        {
            return _context.Courses.OrderBy(co => co.Sigle).ToList();
        }

        public ICollection<Courses> GetProgramCourses(string programTitle)
        {
            return _context.Courses.Where(co => co.ProgramTitle == programTitle)
                .ToList();
        }

        public ICollection<Courses> GetProgramCoursesByProgram(List<string> programsTitles)
        {
            return _context.Courses
                .Where(co => programsTitles.Contains(co.ProgramTitle))
                .ToList();
        }

        public ICollection<Courses> GetProgramCoursesBySigle(List<string> coursesSigles)
        {
            return _context.Courses
                .Where(co => coursesSigles.Contains(co.Sigle))
                .ToList();
        }

        public ICollection<Course1> GetSigleName(ICollection<string> coursesIds)
        {
            return _context.Courses.Where(c => coursesIds.Contains(c.Sigle))
                .Select(c => new Course1
                {
                    Sigle = c.Sigle,
                    FullName = c.FullName,
                    Credits = c.Credits,
                    ProgramTitle = c.ProgramTitle
                })
                .ToList();
        }

        public ICollection<Courses> GetSessionCoursePrice(UserSessionInfos userSessionInfos)
        {
            var test1 = _context.UserCourses
                .Where(uc => uc.PermanentCode == userSessionInfos.PermanentCode)
                .Select(uc => uc.CCourseId)
                .ToList();
            var test2 = _context.ClassesCourses
                .Where(cc => test1.Contains(cc.Id) && cc.SessionCourse == userSessionInfos.SessionCourse && cc.YearCourse == userSessionInfos.YearCourse)
                .Select(cc => cc.CourseSigle)
                .ToList();
            return _context.Courses
                .Where(c => test2.Contains(c.Sigle))
                .ToList();
        }

        /*UPDATE*/

        /*DELETE*/
    }
}
