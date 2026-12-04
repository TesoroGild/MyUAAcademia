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
        int CountStudentsToProcess();
        PhaseInfo GetPhaseInfo(string permanentCode);
        ReviewResult ValidateTitles(IReadOnlyCollection<string> titles);
        ReviewResult Apply(string permanentCode, string? appliedByCode, IReadOnlyCollection<string> titles);
    }
}