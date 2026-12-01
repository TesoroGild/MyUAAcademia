using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IUserCourseService
    {
        Task<ReviewResult> UpdateRegistrationsAsync(UsersCoursesList request);
    }
}