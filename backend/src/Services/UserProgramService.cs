using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Services
{
    public class UserProgramService : IUserProgramService
    {
        public UserProgramEnrollmentDto setEstimatedDates(UserProgramEnrollmentDto userProgramToRegister, Grade grade)
        {
            DateTime enrollmentDate = DateTime.Now;
            DateOnly enrollmentDateOnly = DateOnly.FromDateTime(enrollmentDate);
            userProgramToRegister.EnrollmentDate = enrollmentDateOnly;
            userProgramToRegister.EndDateEstimate = grade switch
            {
                Grade.Doctorate => enrollmentDateOnly.AddYears(4),
                Grade.Bachelor => enrollmentDateOnly.AddYears(3),
                Grade.Master or Grade.Certificate => enrollmentDateOnly.AddYears(2),
                _ => throw new ArgumentException($"Grade non reconnu : {grade}")
            };

            return userProgramToRegister;
        }
    }
}
