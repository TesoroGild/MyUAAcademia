using AutoMapper;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Services
{
    public class UserProgramService : IUserProgramService
    {
        public IUserProgramInterface _userProgramInterface;
        private readonly IProgramInterface _programInterface;
        private readonly IMapper _mapper;
        private readonly ISessionCalendar _sessionCalendar;

        public UserProgramService(IUserProgramInterface userProgramInterface, IProgramInterface programInterface, IMapper mapper,
            ISessionCalendar sessionCalendar)
        {
            _userProgramInterface = userProgramInterface;
            _programInterface = programInterface;
            _mapper = mapper;
            _sessionCalendar = sessionCalendar;
        }

        public DateOnly SetEstimatedEndDates(UserProgramEnrollmentDto userProgramToRegister, Grade grade, DateTime now)
        {
            DateOnly appliedDateOnly = DateOnly.FromDateTime(now);
            return grade switch
            {
                Grade.Doctorate => appliedDateOnly.AddYears(4),
                Grade.Bachelor => appliedDateOnly.AddYears(3),
                Grade.Master or Grade.Certificate => appliedDateOnly.AddYears(2),
                _ => throw new ArgumentException($"Grade non reconnu : {grade}")
            };
        }

        public ReviewResult Review(string adminCode, ReviewApplicationsDto dto)
        {
            var titles = dto.Decisions.Select(d => d.Title).ToList();

            if (titles.Count == 0 || titles.Distinct().Count() != titles.Count)
                return new(ReviewOutcome.BadRequest, "Liste de décisions invalide.");

            var enrollments = _userProgramInterface.GetEnrollments(dto.PermanentCode, titles);

            if (enrollments.Count != titles.Count)
                return new(ReviewOutcome.NotFound, "Candidature introuvable.");

            // 1. tout valider AVANT de modifier quoi que ce soit
            foreach (var d in dto.Decisions)
            {
                var e = enrollments.First(x => x.Title == d.Title);
                if (!ApplicationStateMachine.CanTransition(ApplicationActor.Admin, e.Status, d.Status))
                    return new(ReviewOutcome.Conflict,
                        $"Transition interdite pour {d.Title} : {e.Status} vers {d.Status}.");
            }

            // 2. appliquer, puis UN seul SaveChanges (EF l'exécute dans une transaction)
            var now = DateTime.UtcNow;
            foreach (var d in dto.Decisions)
            {
                var e = enrollments.First(x => x.Title == d.Title);
                e.Status = d.Status;
                e.ReviewedAt = now;
                e.ReviewedByCode = adminCode;
                e.RefusalReason = d.Status == ApplicationStatus.Refused ? d.Reason : null;
            }

            _userProgramInterface.Save();
            return new(ReviewOutcome.Ok);
        }

        public static DateOnly EstimateEndDate(Grade grade, DateOnly start) => grade switch
        {
            Grade.Doctorate => start.AddYears(4),
            Grade.Bachelor => start.AddYears(3),
            Grade.Master or Grade.Certificate => start.AddYears(2),
            _ => throw new ArgumentException($"Grade non reconnu : {grade}")
        };

        public ReviewResult Respond(string permanentCode, RespondApplicationsDto dto)
        {
            var titles = dto.Decisions.Select(d => d.Title).ToList();

            if (titles.Count == 0 || titles.Distinct().Count() != titles.Count)
                return new(ReviewOutcome.BadRequest, "Liste de décisions invalide.");

            var enrollments = _userProgramInterface.GetEnrollments(permanentCode, titles);

            if (enrollments.Count != titles.Count)
                return new(ReviewOutcome.NotFound, "Candidature introuvable.");

            // 1. valider les transitions
            foreach (var d in dto.Decisions)
            {
                var e = enrollments.First(x => x.Title == d.Title);
                if (!ApplicationStateMachine.CanTransition(ApplicationActor.Student, e.Status, d.Status))
                    return new(ReviewOutcome.Conflict,
                        $"Transition interdite pour {d.Title} : {e.Status} vers {d.Status}.");
            }

            // 2. l'étudiant ne doit pas se retrouver sans aucune voie
            var resulting = _userProgramInterface.GetStudentPrograms(permanentCode)
                .Select(p => dto.Decisions.FirstOrDefault(d => d.Title == p.Title)?.Status ?? p.Status);

            if (!ApplicationRules.HasPathForward(resulting))
                return new(ReviewOutcome.BadRequest, "Vous devez conserver au moins un programme.");

            // 3. appliquer, un seul SaveChanges
            var now = DateTime.UtcNow;
            var today = _sessionCalendar.Today();   // jour à Toronto (le jour UTC change à 19 h en hiver)

            foreach (var d in dto.Decisions)
            {
                var e = enrollments.First(x => x.Title == d.Title);
                e.Status = d.Status;
                e.RespondedAt = now;

                if (d.Status == ApplicationStatus.Enrolled)
                {
                    e.EnrollmentDate = now;   // moment de l'acceptation (minuit UTC tombait la veille au soir à Toronto)
                    e.EndDateEstimate = EstimateEndDate(e.Programs.Grade, today);
                }
            }

            _userProgramInterface.Save();
            return new(ReviewOutcome.Ok);
        }

        public List<ProgramDto> BuildStudentPrograms(string permanentCode)
        {
            var enrollments = _userProgramInterface.GetStudentPrograms(permanentCode)
                .ToDictionary(e => e.Title);
            var programs = _programInterface.GetPrograms(enrollments.Keys.ToList());
            var dtos = _mapper.Map<List<ProgramDto>>(programs);

            foreach (var dto in dtos)
            {
                var e = enrollments[dto.Title];
                dto.Status = e.Status;
                dto.AppliedAt = e.AppliedAt;
                dto.ReviewedAt = e.ReviewedAt;
                dto.RespondedAt = e.RespondedAt;
                dto.RefusalReason = e.RefusalReason;
                dto.HasFinished = e.HasFinished;
            }
            return dtos;
        }

        public int CountStudentsToProcess() =>
            _userProgramInterface.GetApplicationCounts().Values
                .Count(c => DossierStatusCalculator.Compute(c) == DossierStatus.ToProcess);

        public PhaseInfo GetPhaseInfo(string permanentCode)
        {
            var counts = ApplicationCountsDto.From(
                _userProgramInterface.GetStudentPrograms(permanentCode).Select(p => p.Status));

            return new PhaseInfo(
                DossierStatusCalculator.ComputePhase(counts),
                DossierStatusCalculator.HasPendingResponse(counts));
        }

        public ReviewResult ValidateTitles(IReadOnlyCollection<string> titles)
        {
            if (titles.Count == 0 || titles.Distinct().Count() != titles.Count)
                return new(ReviewOutcome.BadRequest, "Liste de programmes invalide.");

            if (titles.Count > ApplicationRules.MaxApplications)
                return new(ReviewOutcome.BadRequest, $"Maximum {ApplicationRules.MaxApplications} programmes.");

            if (_programInterface.GetPrograms(titles.ToList()).Count != titles.Count)
                return new(ReviewOutcome.BadRequest, "Programme inconnu.");

            return new(ReviewOutcome.Ok);
        }

        public ReviewResult Apply(string permanentCode, string? appliedByCode, IReadOnlyCollection<string> titles)
        {
            var valid = ValidateTitles(titles);
            if (valid.Outcome != ReviewOutcome.Ok) return valid;

            var existing = _userProgramInterface.GetStudentPrograms(permanentCode);

            // la clé (code, titre) interdit de postuler deux fois, même après un refus
            if (existing.Any(e => titles.Contains(e.Title)))
                return new(ReviewOutcome.Conflict, "Une candidature existe déjà pour l'un de ces programmes.");

            var living = existing.Count(e => ApplicationRules.CountsTowardLimit(e.Status, e.HasFinished));
            if (living + titles.Count > ApplicationRules.MaxApplications)
                return new(ReviewOutcome.BadRequest,
                    $"Maximum {ApplicationRules.MaxApplications} candidatures actives ({living} déjà en cours).");

            var now = DateTime.UtcNow;
            _userProgramInterface.AddApplications(titles.Select(t => new UserProgramEnrollment
            {
                PermanentCode = permanentCode,
                Title = t,
                Status = ApplicationStatus.Pending,
                AppliedAt = now,
                AppliedByCode = appliedByCode
            }).ToList());

            return new(ReviewOutcome.Ok);
        }
    }
}