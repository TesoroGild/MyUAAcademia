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
        ISessionCalendar sessionCalendar) : IUserCourseService
    {
        public const string RegistrationClosed = "REGISTRATION_CLOSED";
        public const string UnknownSession = "UNKNOWN_SESSION";

        private const double GeneralExpenses = 245, SportsAdministrationFees = 120,
            DentalInsurance = 120, InsuranceFees = 250, RefundsAndAdjustments = 120;

        private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-CA");

        public async Task<ReviewResult> UpdateRegistrationsAsync(UsersCoursesList request)
        {
            var toAdd = (request.CCourseIdsToAdd ?? []).Distinct().ToList();
            var toDrop = (request.CCourseIdsToDrop ?? []).Distinct().Except(toAdd).ToList();
            var students = (request.PermanentCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();

            if (students.Count == 0)
                return new(ReviewOutcome.BadRequest, "Aucun étudiant.");
            if (toAdd.Count == 0 && toDrop.Count == 0)
                return new(ReviewOutcome.BadRequest, "Aucun cours à inscrire ou à retirer.");

            // ── 1. Tout valider avant d'écrire ─────────────────────────────────
            var requested = classeCourseInterface.GetClassesCourses(toAdd.Concat(toDrop));
            if (requested.Count != toAdd.Count + toDrop.Count)
                return new(ReviewOutcome.NotFound, "Cours introuvable.");

            foreach (var cc in requested)
            {
                var calendar = sessionCalendar.Find(cc.SessionCourse, cc.YearCourse);
                if (calendar is null)
                    return new(ReviewOutcome.BadRequest, $"Session inconnue : {cc.SessionCourse} {cc.YearCourse}.", UnknownSession);

                var closed = ClosedMessage(calendar);
                if (closed is not null)
                    return new(ReviewOutcome.Conflict, closed, RegistrationClosed);
            }

            var registered = new Dictionary<string, HashSet<int>>();
            foreach (var code in students)
            {
                if (!userInterface.StudentExists(code))
                    return new(ReviewOutcome.NotFound, $"Étudiant introuvable : {code}.");
                registered[code] = userCourseInterface.GetStudentClasseCourse(code).ToHashSet();
            }

            var allIds = registered.Values.SelectMany(s => s).Concat(toAdd).Concat(toDrop).Distinct();
            var classesCourses = classeCourseInterface.GetClassesCourses(allIds).ToDictionary(cc => cc.Id);

            // ── 2. Appliquer : tout ou rien ────────────────────────────────────
            await using var transaction = await context.Database.BeginTransactionAsync();

            foreach (var code in students)
            {
                var current = registered[code];
                var adds = toAdd.Where(id => !current.Contains(id)).ToList();
                var drops = toDrop.Where(current.Contains).ToList();
                if (adds.Count == 0 && drops.Count == 0) continue;

                if (drops.Count > 0)
                {
                    await userCourseInterface.DropCourses(drops.Select(id => new UserCourse { PermanentCode = code, CCourseId = id }).ToList());
                    foreach (var sigle in drops.Select(id => classesCourses[id].CourseSigle))
                        if (bulletinInterface.CourseExists(code, sigle))
                            await bulletinInterface.RemoveCourseTranscript(new Bulletins { PermanentCode = code, Sigle = sigle });
                }

                if (adds.Count > 0)
                {
                    await userCourseInterface.RegisterStudentsToCoursesAsync(adds.Select(id => new UserCourse { PermanentCode = code, CCourseId = id }).ToList());
                    foreach (var sigle in adds.Select(id => classesCourses[id].CourseSigle))
                        if (!bulletinInterface.CourseExists(code, sigle))
                            bulletinInterface.CreateBulletin(new Bulletins { PermanentCode = code, Sigle = sigle });
                }

                var after = current.Except(drops).Concat(adds).Where(classesCourses.ContainsKey).ToHashSet();
                var touchedSessions = adds.Concat(drops)
                    .Select(id => (classesCourses[id].SessionCourse, classesCourses[id].YearCourse))
                    .Distinct();

                foreach (var (session, year) in touchedSessions)
                {
                    var sessionCourses = after.Select(id => classesCourses[id])
                        .Where(cc => cc.SessionCourse == session && cc.YearCourse == year)
                        .ToList();
                    UpsertBill(code, session, year, sessionCourses);
                }
            }

            await transaction.CommitAsync();
            return new(ReviewOutcome.Ok);
        }

        private string? ClosedMessage(SessionCalendarInfo c) => sessionCalendar.GetPhaseToday(c) switch
        {
            SessionPhase.Registration => null,
            SessionPhase.NotOpen => $"Les inscriptions pour {c.Label} ouvriront le {c.OpensAt.ToString("d MMMM yyyy", Fr)}.",
            _ => $"Les inscriptions pour {c.Label} sont fermées depuis le {c.ModificationDeadline.ToString("d MMMM yyyy", Fr)}."
        };

        private void UpsertBill(string code, string session, string year, List<ClassesCourses> sessionCourses)
        {
            var bill = billInterface.FindBill(session, year, code);

            if (sessionCourses.Count == 0)
            {
                if (bill is not null) billInterface.DeleteBill(bill);
                return;
            }

            var amount = sessionCourses.Sum(cc => cc.Course.Price);

            if (bill is null)
            {
                var now = DateTime.UtcNow;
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
            if (billInterface.UpdateBill(bill) < 0)
                throw new InvalidOperationException($"Échec de la mise à jour de la facture {session} {year} de {code}.");
        }
    }
}
