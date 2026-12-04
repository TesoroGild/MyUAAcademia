using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Globalization;

namespace MyUAAcademiaB.Services
{
    public class UserCourseService(
        DataContext context,
        IUserCourseInterface userCourseInterface,
        IClasseCourseInterface classeCourseInterface,
        IBillInterface billInterface,
        IBulletinInterface bulletinInterface,
        IUserInterface userInterface,
        IUserProgramInterface userProgramInterface,
        ISessionCalendar sessionCalendar) : IUserCourseService
    {
        public const string RegistrationClosed = "REGISTRATION_CLOSED";
        public const string SessionFinished = "SESSION_FINISHED";
        public const string ScheduleConflict = "SCHEDULE_CONFLICT";
        public const string MaxCoursesReached = "MAX_COURSES_REACHED";
        public const string NotInProgram = "NOT_IN_PROGRAM";
        public const string UnknownSession = "UNKNOWN_SESSION";

        public const int MaxCoursesPerSession = 5;

        private const double GeneralExpenses = 245, SportsAdministrationFees = 120,
            DentalInsurance = 120, InsuranceFees = 250, RefundsAndAdjustments = 120;

        private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-CA");

        private record StudentPlan(string Code, HashSet<int> Current, List<int> Adds, List<int> Drops, HashSet<int> After);

        public async Task<ReviewResult> UpdateRegistrationsAsync(RegistrationActor actor, UsersCoursesList request)
        {
            var toAdd = (request.CCourseIdsToAdd ?? []).Distinct().ToList();
            var toDrop = (request.CCourseIdsToDrop ?? []).Distinct().Except(toAdd).ToList();
            var students = (request.PermanentCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();

            if (students.Count == 0)
                return new(ReviewOutcome.BadRequest, "Aucun étudiant.");
            if (toAdd.Count == 0 && toDrop.Count == 0)
                return new(ReviewOutcome.BadRequest, "Aucun cours à inscrire ou à retirer.");

            // ── 1. Séances : existence, session, fenêtre ───────────────────────
            var requested = classeCourseInterface.GetClassesCourses(toAdd.Concat(toDrop));
            if (requested.Count != toAdd.Count + toDrop.Count)
                return new(ReviewOutcome.NotFound, "Cours introuvable.");

            var late = new HashSet<int>();   // séances ajoutées par le personnel hors période

            foreach (var cc in requested)
            {
                // La session est celle du cours, jamais celle de la date du jour
                var calendar = sessionCalendar.Find(cc.SessionCourse, cc.YearCourse);
                if (calendar is null)
                    return new(ReviewOutcome.BadRequest, $"Session inconnue : {cc.SessionCourse} {cc.YearCourse}.", UnknownSession);

                var phase = sessionCalendar.GetPhaseToday(calendar);
                if (phase == SessionPhase.Registration) continue;

                // Le personnel peut inscrire hors délai, sauf dans une session terminée ; un retrait reste soumis à la fenêtre
                if (actor.IsStaff && toAdd.Contains(cc.Id))
                {
                    if (phase == SessionPhase.Finished)
                        return new(ReviewOutcome.Conflict, FinishedMessage(calendar), SessionFinished);
                    late.Add(cc.Id);
                    continue;
                }

                return new(ReviewOutcome.Conflict, ClosedMessage(calendar, phase), RegistrationClosed);
            }

            // ── 2. Règles par étudiant, toujours avant d'écrire ───────────────
            var registered = new Dictionary<string, HashSet<int>>();
            foreach (var code in students)
            {
                if (!userInterface.StudentExists(code))
                    return new(ReviewOutcome.NotFound, $"Étudiant introuvable : {code}.");
                registered[code] = userCourseInterface.GetStudentClasseCourse(code).ToHashSet();
            }

            // Session, horaire et prix de tous les cours concernés (déjà suivis + demandés)
            var allIds = registered.Values.SelectMany(s => s).Concat(toAdd).Concat(toDrop).Distinct();
            var classesCourses = classeCourseInterface.GetClassesCourses(allIds).ToDictionary(cc => cc.Id);

            var plans = new List<StudentPlan>();
            foreach (var code in students)
            {
                var current = registered[code];
                var adds = toAdd.Where(id => !current.Contains(id)).ToList();
                var drops = toDrop.Where(current.Contains).ToList();
                if (adds.Count == 0 && drops.Count == 0) continue;

                var after = current.Except(drops).Concat(adds).Where(classesCourses.ContainsKey).ToHashSet();

                if (adds.Count > 0)
                {
                    var refusal = CheckAdds(code, adds, after, classesCourses);
                    if (refusal is not null) return refusal;
                }

                plans.Add(new StudentPlan(code, current, adds, drops, after));
            }

            // ── 3. Appliquer : tout ou rien ────────────────────────────────────
            var now = DateTime.UtcNow;   // PostgreSQL (timestamptz) n'accepte que l'UTC
            await using var transaction = await context.Database.BeginTransactionAsync();

            foreach (var plan in plans)
            {
                if (plan.Drops.Count > 0)
                {
                    await userCourseInterface.DropCourses(plan.Drops.Select(id => new UserCourse { PermanentCode = plan.Code, CCourseId = id }).ToList());
                    foreach (var sigle in plan.Drops.Select(id => classesCourses[id].CourseSigle))
                        if (bulletinInterface.CourseExists(plan.Code, sigle))
                            await bulletinInterface.RemoveCourseTranscript(new Bulletins { PermanentCode = plan.Code, Sigle = sigle });
                }

                if (plan.Adds.Count > 0)
                {
                    await userCourseInterface.RegisterStudentsToCoursesAsync(plan.Adds.Select(id => new UserCourse
                    {
                        PermanentCode = plan.Code,
                        CCourseId = id,
                        EnrolledAt = now,
                        EnrolledByCode = actor.IsStaff ? actor.Code : null,
                        IsLateRegistration = late.Contains(id)
                    }).ToList());

                    // Un bulletin par (étudiant, sigle) : il existe déjà si le cours a été suivi lors d'une session précédente
                    foreach (var sigle in plan.Adds.Select(id => classesCourses[id].CourseSigle))
                        if (!bulletinInterface.CourseExists(plan.Code, sigle))
                            bulletinInterface.CreateBulletin(new Bulletins { PermanentCode = plan.Code, Sigle = sigle });
                }

                // Facture de chaque session touchée : recalculée à partir des cours restants
                var touchedSessions = plan.Adds.Concat(plan.Drops)
                    .Select(id => (classesCourses[id].SessionCourse, classesCourses[id].YearCourse))
                    .Distinct();

                foreach (var (session, year) in touchedSessions)
                {
                    var sessionCourses = plan.After.Select(id => classesCourses[id])
                        .Where(cc => cc.SessionCourse == session && cc.YearCourse == year)
                        .ToList();
                    UpsertBill(plan.Code, session, year, sessionCourses, now);
                }
            }

            await transaction.CommitAsync();
            return new(ReviewOutcome.Ok);
        }

        // Programme, maximum par session, conflits d'horaire : pour l'étudiant comme pour le personnel
        private ReviewResult? CheckAdds(string code, List<int> adds, HashSet<int> after, Dictionary<int, ClassesCourses> classesCourses)
        {
            var programs = userProgramInterface.GetStudentPrograms(code)
                .Where(p => p.Status == ApplicationStatus.Enrolled && !p.HasFinished)
                .Select(p => p.Title)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var outside = adds.Select(id => classesCourses[id]).FirstOrDefault(cc => !programs.Contains(cc.Course.ProgramTitle));
            if (outside is not null)
                return new(ReviewOutcome.Conflict,
                    $"{outside.CourseSigle} ne fait pas partie d'un programme auquel l'étudiant {code} est inscrit.", NotInProgram);

            foreach (var session in adds.Select(id => classesCourses[id]).GroupBy(cc => (cc.SessionCourse, cc.YearCourse)))
            {
                var count = after.Count(id => classesCourses[id].SessionCourse == session.Key.SessionCourse
                                           && classesCourses[id].YearCourse == session.Key.YearCourse);
                if (count > MaxCoursesPerSession)
                    return new(ReviewOutcome.Conflict,
                        $"Maximum {MaxCoursesPerSession} cours par session ({session.Key.SessionCourse} {session.Key.YearCourse}).", MaxCoursesReached);
            }

            foreach (var id in adds)
            {
                var added = classesCourses[id];
                var clash = after.Where(other => other != id)
                    .Select(other => classesCourses[other])
                    .Where(o => o.SessionCourse == added.SessionCourse && o.YearCourse == added.YearCourse)
                    .FirstOrDefault(o => Overlaps(added, o));
                if (clash is not null)
                    return new(ReviewOutcome.Conflict, $"Conflit avec {clash.CourseSigle} ({clash.Jours} {clash.StartTime}).", ScheduleConflict);
            }

            return null;
        }

        public static bool Overlaps(ClassesCourses a, ClassesCourses b)
        {
            if (!string.Equals(a.Jours?.Trim(), b.Jours?.Trim(), StringComparison.OrdinalIgnoreCase)) return false;

            var inv = CultureInfo.InvariantCulture;
            if (TimeOnly.TryParse(a.StartTime, inv, out var aStart) && TimeOnly.TryParse(a.EndTime, inv, out var aEnd)
                && TimeOnly.TryParse(b.StartTime, inv, out var bStart) && TimeOnly.TryParse(b.EndTime, inv, out var bEnd))
                return aStart < bEnd && bStart < aEnd;

            return a.StartTime == b.StartTime;
        }

        public static string ClosedMessage(SessionCalendarInfo c, SessionPhase phase) => phase == SessionPhase.NotOpen
            ? $"Les inscriptions pour {c.Label} ouvriront le {c.OpensAt.ToString("d MMMM yyyy", Fr)}."
            : $"Les inscriptions pour {c.Label} sont fermées depuis le {c.ModificationDeadline.ToString("d MMMM yyyy", Fr)}.";

        public static string FinishedMessage(SessionCalendarInfo c) =>
                $"La session {c.Label} est terminée depuis le {c.End.ToString("d MMMM yyyy", Fr)}.";

        private void UpsertBill(string code, string session, string year, List<ClassesCourses> sessionCourses, DateTime now)
        {
            var bill = billInterface.FindBill(session, year, code);

            // Plus aucun cours dans la session : retrait sans frais, la facture disparaît
            if (sessionCourses.Count == 0)
            {
                if (bill is not null) billInterface.DeleteBill(bill);
                return;
            }

            var amount = sessionCourses.Sum(cc => cc.Course.Price);

            if (bill is null)
            {
                billInterface.CreateBill(new Bills
                {
                    SessionStudy = session,
                    YearStudy = year,
                    PermanentCode = code,
                    DateOfIssue = now,
                    DeadLine = now.AddMonths(1),
                    Amount = amount,
                    GeneralExpenses = GeneralExpenses,
                    SportsAdministrationFees = SportsAdministrationFees,
                    DentalInsurance = DentalInsurance,
                    InsuranceFees = InsuranceFees,
                    RefundsAndAdjustments = RefundsAndAdjustments
                });
                return;
            }

            bill.Amount = amount;
            // UpdateBill renvoie -1 en cas d'erreur : on lève une exception pour annuler la transaction
            if (billInterface.UpdateBill(bill) < 0)
                throw new InvalidOperationException($"Échec de la mise à jour de la facture {session} {year} de {code}.");
        }
    }
}