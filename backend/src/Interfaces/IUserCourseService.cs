using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IUserCourseService
    {
        Task<ReviewResult> UpdateRegistrationsAsync(RegistrationActor actor, UsersCoursesList request);
    }
}