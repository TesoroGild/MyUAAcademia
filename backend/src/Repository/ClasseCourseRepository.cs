using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Threading.Tasks;

namespace MyUAAcademiaB.Repository
{
    public class ClasseCourseRepository : IClasseCourseInterface
    {
        private readonly DataContext _context;
        public ClasseCourseRepository(DataContext context)
        {
            _context = context;
        }

        /*BOOL*/
        public bool IsClasseExist(string classeCourseId)
        {
            return _context.ClassesCourses.Any(cc => cc.Id.ToString().Equals(classeCourseId));
        }


        /*CREATE*/
        public ClassesCourses ScheduleACourse(ClassesCourses classesCourses)
        {
            _context.Add(classesCourses);
            _context.SaveChanges();
            return classesCourses;
        }

        public int AddClassesCourses(IEnumerable<ClassesCourses> classesCourses)
        {
            _context.ClassesCourses.AddRange(classesCourses);
            return _context.SaveChanges();
        }


        /*READ*/
        public ICollection<ClassesCourses> GetClasseCourse()
        {
            return _context.ClassesCourses.OrderBy(cc => cc.YearCourse).ToList();
        }

        public ICollection<ClassesCourses> GetClasseCoursesByProgram(string title)
        {
            return _context.ClassesCourses
                .Include(cc => cc.Course)
                .Where(cc => cc.Course.ProgramTitle == title)
                .OrderBy(cc => cc.YearCourse)
                .ToList();
        }

        public ICollection<ClasseCourses1> GetClasseCourseById(ICollection<int> courseIds)
        {
            return _context.ClassesCourses.Where(cc => courseIds.Contains(cc.Id))
                .Select(cc => new ClasseCourses1
                {
                    CourseId = cc.CourseSigle,
                    SessionCourse = cc.SessionCourse,
                    YearCourse = cc.YearCourse
                })
                .OrderBy(cc => cc.CourseId)
                .ToList();
        }

        public ICollection<ClassesCourses> GetClasseCourseByProgramSession(ICollection<string> coursesSigle, string session, string year)
        {
            return _context.ClassesCourses.Where(cc => coursesSigle.Contains(cc.CourseSigle) && cc.SessionCourse == session && cc.YearCourse == year)
                .OrderBy(cc => cc.CourseSigle).ToList();
        }

        public async Task<ICollection<ClasseCoursesProgramDto>> GetProfessorCourses(string profCode)
        {
            return await _context.ClassesCourses
                .Where(cc => cc.TaughtBy == profCode)
                .Select(cc => new ClasseCoursesProgramDto
                {
                    Id = cc.Id,
                    ClasseName = cc.ClasseName,
                    CourseSigle = cc.CourseSigle,
                    Jours = cc.Jours,
                    StartTime = cc.StartTime,
                    EndTime = cc.EndTime,
                    SessionCourse = cc.SessionCourse,
                    YearCourse = cc.YearCourse,
                    EmployeeCode = cc.EmployeeCode,
                    TaughtBy = cc.TaughtBy,
                    ProgramTitle = cc.Course.Program.ProgramName,
                    Grade = cc.Course.Program.Grade
                })
                .ToListAsync();
        }

        public ICollection<Courses> GetSessionCourses(string sessionStudy, string yearStudy, IEnumerable<string> classeCourseId)
        {
            return _context.ClassesCourses
                .Where(cc => cc.SessionCourse == sessionStudy
                    && cc.YearCourse == yearStudy
                    && classeCourseId.Contains(cc.Course.FullName))
                .Select(cc => cc.Course)
                .ToList();
        }

        public ICollection<ClassesCourses> GetStudentSessionCourse(UserSessionInfos userSessionInfos)
        {
            var userCoursesIds = _context.UserCourses
                .Where(uc => uc.PermanentCode == userSessionInfos.PermanentCode)
                .Select(uc => uc.CCourseId)
                .ToList();
            return _context.ClassesCourses
                .Where(cc => userCoursesIds.Contains(cc.Id) && cc.SessionCourse == userSessionInfos.SessionCourse && cc.YearCourse == userSessionInfos.YearCourse)
                .ToList();
        }

        public ICollection<string> GetCoursesSigle(List<int> courseIds)
        {
            return _context.ClassesCourses.Where(cc => courseIds.Contains(cc.Id))
                .Select(cc => cc.CourseSigle)
                .ToList();
        }

        public ICollection<ClassesCourses> GetClassesCourses(IEnumerable<int> ids)
        {
            var list = ids.Distinct().ToList();
            return _context.ClassesCourses.Include(cc => cc.Course).Where(cc => list.Contains(cc.Id)).ToList();
        }

        public ICollection<ClasseCoursesName> GetAvailableClassesCourses(string sessionCourse, string yearCourse, IEnumerable<string> programTitles)
        {
            var titles = programTitles.ToList();
            return _context.ClassesCourses
                .Where(cc => cc.SessionCourse == sessionCourse
                    && cc.YearCourse == yearCourse
                    && titles.Contains(cc.Course.ProgramTitle))
                .OrderBy(cc => cc.CourseSigle)
                .Select(cc => new ClasseCoursesName
                {
                    Id = cc.Id,
                    Sigle = cc.CourseSigle,
                    FullName = cc.Course.FullName,
                    Credits = cc.Course.Credits,
                    ClasseName = cc.ClasseName,
                    ProgramTitle = cc.Course.ProgramTitle,
                    Jours = cc.Jours,
                    StartTime = cc.StartTime,
                    EndTime = cc.EndTime,
                    SessionCourse = cc.SessionCourse,
                    YearCourse = cc.YearCourse
                })
                .ToList();
        }

        public ICollection<ClassesCourses> GetSessionClassesCourses(string sessionCourse, string yearCourse) =>
            _context.ClassesCourses.AsNoTracking()
                .Where(cc => cc.SessionCourse == sessionCourse && cc.YearCourse == yearCourse)
                .OrderBy(cc => cc.Id)
                .ToList();


        /*UPDATE*/
        public ClassesCourses UpdateACourse(ClassesCourses classesCourses)
        {
            _context.Update(classesCourses);
            _context.SaveChanges();
            return classesCourses;
        }

        public async Task<int> AddProfessor(ProfCCoursesIdDto profCourseIds)
        {
            var classeCourse = await _context.ClassesCourses
                .FirstOrDefaultAsync(cc => cc.Id == profCourseIds.ClassCourseId);

            if (classeCourse == null)
                return 0;

            classeCourse.TaughtBy = profCourseIds.ProfessorCode;

            return await _context.SaveChangesAsync();
        }
    }
}
