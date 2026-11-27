using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IUserProgramService
    {
        DateOnly SetEstimatedEndDates(UserProgramEnrollmentDto userProgramToRegister, Grade grade, DateTime now);
        ReviewResult Review(string adminCode, ReviewApplicationsDto dto);
        ReviewResult Respond(string permanentCode, RespondApplicationsDto dto);
        List<ProgramDto> BuildStudentPrograms(string permanentCode);
        bool NeedsProgramChoice(string permanentCode);
        int CountStudentsToProcess();
    }
}