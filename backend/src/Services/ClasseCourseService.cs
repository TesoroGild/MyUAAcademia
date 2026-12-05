using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Services
{
    public class ClasseCourseService(
        IClasseCourseInterface classeCourseInterface,
        IUserProgramInterface userProgramInterface,
        ISessionCalendar sessionCalendar,
        ICourseInterface courseInterface) : IClasseCourseService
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

        public const string SameSession = "SAME_SESSION";
        public const string TargetSessionClosed = "TARGET_SESSION_CLOSED";
        public const string TargetSessionTooFar = "TARGET_SESSION_TOO_FAR";
        public const string NothingToCopy = "NOTHING_TO_COPY";

        public CopySessionResult CopySession(RegistrationActor actor, CopySessionDto dto)
        {
            var from = sessionCalendar.Find(dto.FromSession, dto.FromYear);
            if (from is null)
                return CopyRefused(new(ReviewOutcome.BadRequest, $"Session inconnue : {dto.FromSession} {dto.FromYear}.", UserCourseService.UnknownSession));
            var to = sessionCalendar.Find(dto.ToSession, dto.ToYear);
            if (to is null)
                return CopyRefused(new(ReviewOutcome.BadRequest, $"Session inconnue : {dto.ToSession} {dto.ToYear}.", UserCourseService.UnknownSession));
            if (from.Session == to.Session && from.Year == to.Year)
                return CopyRefused(new(ReviewOutcome.BadRequest, "Les sessions de départ et d'arrivée sont identiques.", SameSession));

            // On prépare une session avant ou pendant ses inscriptions, et au plus celles de l'année prochaine
            var today = sessionCalendar.Today();
            var phase = sessionCalendar.GetPhase(to, today);
            if (phase is not (SessionPhase.NotOpen or SessionPhase.Registration))
                return CopyRefused(new(ReviewOutcome.Conflict,
                    $"Impossible de préparer {to.Label} : les modifications sont closes depuis le {to.ModificationDeadline.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-CA"))}.",
                    TargetSessionClosed));
            if (to.Year > today.Year + 1)
                return CopyRefused(new(ReviewOutcome.Conflict,
                    $"{to.Label} est trop loin : on prépare au plus les sessions de l'année prochaine.", TargetSessionTooFar));

            var sources = classeCourseInterface.GetSessionClassesCourses(from.Session, from.Year.ToString());
            if (sources.Count == 0)
                return CopyRefused(new(ReviewOutcome.NotFound, $"Aucune séance à copier pour {from.Label}.", NothingToCopy));

            var occupied = classeCourseInterface.GetSessionClassesCourses(to.Session, to.Year.ToString()).ToList();
            var copies = new List<ClassesCourses>();
            var skipped = new List<string>();
            var withoutProfessor = 0;

            foreach (var src in sources)
            {
                var copy = new ClassesCourses
                {
                    ClasseName = src.ClasseName,
                    CourseSigle = src.CourseSigle,
                    Jours = src.Jours,
                    StartTime = src.StartTime,
                    EndTime = src.EndTime,
                    SessionCourse = to.Session,
                    YearCourse = to.Year.ToString(),
                    EmployeeCode = actor.Code,                         // qui a créé la séance
                    TaughtBy = dto.KeepProfessors ? src.TaughtBy : null
                };

                // Salle déjà prise à ce créneau : on ne copie pas (relancer la copie ne crée donc rien de plus)
                if (occupied.Any(o => o.ClasseName == copy.ClasseName && UserCourseService.Overlaps(o, copy)))
                {
                    skipped.Add($"{src.CourseSigle} ({src.Jours} {src.StartTime}, {src.ClasseName})");
                    continue;
                }

                // Professeur déjà pris à ce créneau : la séance est copiée sans professeur, à réassigner
                if (copy.TaughtBy is not null && occupied.Any(o => o.TaughtBy == copy.TaughtBy && UserCourseService.Overlaps(o, copy)))
                {
                    copy.TaughtBy = null;
                    withoutProfessor++;
                }

                copies.Add(copy);
                occupied.Add(copy);
            }

            if (copies.Count > 0)
                classeCourseInterface.AddClassesCourses(copies);

            return new(new ReviewResult(ReviewOutcome.Ok), copies.Count, withoutProfessor, skipped);
        }

        private static CopySessionResult CopyRefused(ReviewResult result) => new(result, 0, 0, []);

        // Page d'inscription du personnel : toutes les séances du programme pour cette session de cette année.
        // Pas de filtre de phase : la consultation reste possible, l'inscription applique ses propres règles.
        public ProgramSessionCoursesResult GetProgramSessionClassesCourses(ProgramSessionDto dto)
        {
            var calendar = sessionCalendar.Find(dto.SessionCourse, dto.YearCourse);
            if (calendar is null)
                return new(new(ReviewOutcome.BadRequest,
                    $"Session inconnue : {dto.SessionCourse} {dto.YearCourse}.", UserCourseService.UnknownSession), []);

            var sigles = courseInterface.GetProgramCourses(dto.ProgramTitle).Select(c => c.Sigle).ToList();

            // Nom et année canoniques ("hiver" envoyé par erreur devient "Hiver")
            var courses = classeCourseInterface.GetClasseCourseByProgramSession(sigles, calendar.Session, calendar.Year.ToString());
            return new(new ReviewResult(ReviewOutcome.Ok), courses);
        }
    }
}