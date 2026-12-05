using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IClasseCourseService
    {
        AvailableCoursesResult GetAvailableCourses(RegistrationActor actor, string permanentCode, SessionKeyDto session);
        CopySessionResult CopySession(RegistrationActor actor, CopySessionDto dto);
        ProgramSessionCoursesResult GetProgramSessionClassesCourses(ProgramSessionDto dto);
    }
}