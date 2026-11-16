using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IUserProgramService
    {
        UserProgramEnrollmentDto setEstimatedDates(UserProgramEnrollmentDto userProgramToRegister, Grade grade);
    }
}
