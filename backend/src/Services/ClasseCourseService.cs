using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Services
{
    public class ClasseCourseService(
        IClasseCourseInterface classeCourseInterface,
        IUserProgramInterface userProgramInterface,
        ISessionCalendar sessionCalendar) : IClasseCourseService
    {
        public AvailableCoursesResult GetAvailableCourses(RegistrationActor actor, string permanentCode, SessionKeyDto session)
        {
            var calendar = sessionCalendar.Find(session.SessionCourse, session.YearCourse);
            if (calendar is null)
                return Refused(new(ReviewOutcome.BadRequest,
                    $"Session inconnue : {session.SessionCourse} {session.YearCourse}.", UserCourseService.UnknownSession));

            // Mêmes règles que l'inscription : l'étudiant pendant la période d'inscription,
            // le personnel tant que la session n'est pas terminée
            var phase = sessionCalendar.GetPhaseToday(calendar);
            if (phase != SessionPhase.Registration)
            {
                if (!actor.IsStaff)
                    return Refused(new(ReviewOutcome.Conflict, UserCourseService.ClosedMessage(calendar, phase), UserCourseService.RegistrationClosed));
                if (phase == SessionPhase.Finished)
                    return Refused(new(ReviewOutcome.Conflict, UserCourseService.FinishedMessage(calendar), UserCourseService.SessionFinished));
            }

            var programs = userProgramInterface.GetStudentPrograms(permanentCode)
                .Where(p => p.Status == ApplicationStatus.Enrolled && !p.HasFinished)
                .Select(p => p.Title)
                .ToList();

            // Nom et année canoniques ("hiver" envoyé par erreur devient "Hiver")
            var courses = classeCourseInterface.GetAvailableClassesCourses(calendar.Session, calendar.Year.ToString(), programs);
            return new(new ReviewResult(ReviewOutcome.Ok), courses);
        }

        private static AvailableCoursesResult Refused(ReviewResult result) => new(result, []);
    }
}