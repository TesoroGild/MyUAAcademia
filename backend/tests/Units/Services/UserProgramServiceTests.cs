using AutoMapper;
using FluentAssertions;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Services;

namespace units.Services
{
    public class UserProgramServiceTests
    {
        private readonly UserProgramService _sut;
        private readonly Mock<IUserProgramInterface> _userProgramInterface = new();
        private readonly Mock<IProgramInterface> _programInterface = new();
        private readonly Mock<IMapper> _mapper = new();
        private readonly Mock<ISessionCalendar> _calendar = new();
        private static readonly DateOnly Today = new(2026, 12, 13);   // jour à Toronto

        public UserProgramServiceTests()
        {
            _calendar.Setup(x => x.Today()).Returns(Today);
            _sut = new UserProgramService(_userProgramInterface.Object, _programInterface.Object, _mapper.Object, _calendar.Object);
        }

        private UserProgramEnrollmentDto NewDto() => new UserProgramEnrollmentDto();

        private const string Code = "STU-1";

        private static UserProgramEnrollment Enr(string title, ApplicationStatus status, Grade grade = Grade.Bachelor) =>
            new() { PermanentCode = Code, Title = title, Status = status, Programs = new Programs { Title = title, Grade = grade } };

        private static ProgEnrFinDto Prog(string title, ApplicationStatus status, bool finished = false) =>
            new() { Title = title, Status = status, HasFinished = finished };

        private static RespondApplicationsDto RespondDto(params (string Title, ApplicationStatus Status)[] decisions)
        {
            var dto = new RespondApplicationsDto { Decisions = [] };
            foreach (var (title, status) in decisions)
                dto.Decisions.Add(new() { Title = title, Status = status });
            return dto;
        }

        private void GivenEnrollments(params UserProgramEnrollment[] enrollments) =>
            _userProgramInterface.Setup(x => x.GetEnrollments(Code, It.IsAny<IEnumerable<string>>()))
                .Returns(enrollments.ToList());

        private void GivenStudentPrograms(params ProgEnrFinDto[] programs) =>
            _userProgramInterface.Setup(x => x.GetStudentPrograms(Code)).Returns(programs.ToList());

        private void GivenKnownPrograms(params string[] titles) =>
            _programInterface.Setup(x => x.GetPrograms(It.IsAny<List<string>>()))
                .Returns((List<string> requested) => titles.Intersect(requested).Select(t => new Programs { Title = t }).ToList());

        private void VerifyNothingSaved() =>
            _userProgramInterface.Verify(x => x.Save(), Times.Never);

        private void VerifyNothingAdded() =>
            _userProgramInterface.Verify(x => x.AddApplications(It.IsAny<List<UserProgramEnrollment>>()), Times.Never);

        [Theory]
        [InlineData(Grade.Doctorate, 4)]
        [InlineData(Grade.Bachelor, 3)]
        [InlineData(Grade.Master, 2)]
        [InlineData(Grade.Certificate, 2)]
        public void SetEstimatedDates_SetsCorrectEndDateEstimate_ByGrade(Grade grade, int expectedYears)
        {
            var dto = NewDto();
            var now = DateTime.Now;
            var result = _sut.SetEstimatedEndDates(dto, grade, now);

            result.Should().Be(DateOnly.FromDateTime(now).AddYears(expectedYears));
        }

        [Theory]
        [InlineData(new[] { ApplicationStatus.Enrolled, ApplicationStatus.Pending }, StudentPhase.Active, false)]
        [InlineData(new[] { ApplicationStatus.Enrolled, ApplicationStatus.Accepted }, StudentPhase.Active, true)]   // admission en attente de réponse
        [InlineData(new[] { ApplicationStatus.Accepted, ApplicationStatus.Pending }, StudentPhase.Choosing, true)]
        [InlineData(new[] { ApplicationStatus.Pending }, StudentPhase.Waiting, false)]
        [InlineData(new[] { ApplicationStatus.Refused }, StudentPhase.Refused, false)]
        [InlineData(new ApplicationStatus[0], StudentPhase.None, false)]
        public void GetPhaseInfo_ReturnsPhaseAndPendingResponse(ApplicationStatus[] statuses, StudentPhase phase, bool pendingResponse)
        {
            _userProgramInterface.Setup(x => x.GetStudentPrograms("STU-1"))
                .Returns(statuses.Select(s => new ProgEnrFinDto { Title = s.ToString(), Status = s }).ToList());

            var info = _sut.GetPhaseInfo("STU-1");

            info.Phase.Should().Be(phase);
            info.HasPendingResponse.Should().Be(pendingResponse);
        }

        // Respond
        [Fact]
        public void Respond_EnrollOneAndDeclineOther_SavesOnceAndSetsEnrollmentFields()
        {
            var a = Enr("A", ApplicationStatus.Accepted, Grade.Bachelor);
            var b = Enr("B", ApplicationStatus.Accepted);
            GivenEnrollments(a, b);
            GivenStudentPrograms(Prog("A", ApplicationStatus.Accepted), Prog("B", ApplicationStatus.Accepted));

            var result = _sut.Respond(Code, RespondDto(("A", ApplicationStatus.Enrolled), ("B", ApplicationStatus.Declined)));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            a.Status.Should().Be(ApplicationStatus.Enrolled);
            b.Status.Should().Be(ApplicationStatus.Declined);
            a.EndDateEstimate.Should().Be(Today.AddYears(3));   // depuis le jour à Toronto, pas le jour UTC
            a.EnrollmentDate!.Value.Kind.Should().Be(DateTimeKind.Utc);
            a.EnrollmentDate.Value.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));   // le moment réel, pas minuit
            a.EnrollmentDate.Should().Be(a.RespondedAt);
            b.EnrollmentDate.Should().BeNull();
            _userProgramInterface.Verify(x => x.Save(), Times.Once);
        }

        [Fact]
        public void Respond_DeclineTheOnlyProgram_ReturnsBadRequest_AndChangesNothing()
        {
            var a = Enr("A", ApplicationStatus.Accepted);
            GivenEnrollments(a);
            GivenStudentPrograms(Prog("A", ApplicationStatus.Accepted));

            var result = _sut.Respond(Code, RespondDto(("A", ApplicationStatus.Declined)));

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            a.Status.Should().Be(ApplicationStatus.Accepted);
            VerifyNothingSaved();
        }

        [Fact]
        public void Respond_DeclineAccepted_WhenAnotherIsPending_ReturnsOk()
        {
            GivenEnrollments(Enr("A", ApplicationStatus.Accepted));
            GivenStudentPrograms(Prog("A", ApplicationStatus.Accepted), Prog("B", ApplicationStatus.Pending));

            var result = _sut.Respond(Code, RespondDto(("A", ApplicationStatus.Declined)));

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _userProgramInterface.Verify(x => x.Save(), Times.Once);
        }

        [Theory]
        [InlineData(ApplicationStatus.Pending)]
        [InlineData(ApplicationStatus.Enrolled)]
        public void Respond_OnNonAcceptedApplication_ReturnsConflict(ApplicationStatus current)
        {
            GivenEnrollments(Enr("A", current));
            GivenStudentPrograms(Prog("A", current));

            var result = _sut.Respond(Code, RespondDto(("A", ApplicationStatus.Enrolled)));

            result.Outcome.Should().Be(ReviewOutcome.Conflict);
            VerifyNothingSaved();
        }

        [Fact]
        public void Respond_OneInvalidTransition_LeavesTheValidOneUntouched()
        {
            var a = Enr("A", ApplicationStatus.Accepted);
            var b = Enr("B", ApplicationStatus.Pending);
            GivenEnrollments(a, b);
            GivenStudentPrograms(Prog("A", ApplicationStatus.Accepted), Prog("B", ApplicationStatus.Pending));

            var result = _sut.Respond(Code, RespondDto(("A", ApplicationStatus.Enrolled), ("B", ApplicationStatus.Enrolled)));

            result.Outcome.Should().Be(ReviewOutcome.Conflict);
            a.Status.Should().Be(ApplicationStatus.Accepted);
            VerifyNothingSaved();
        }

        [Fact]
        public void Respond_UnknownTitle_ReturnsNotFound()
        {
            GivenEnrollments();

            var result = _sut.Respond(Code, RespondDto(("A", ApplicationStatus.Enrolled)));

            result.Outcome.Should().Be(ReviewOutcome.NotFound);
            VerifyNothingSaved();
        }

        [Theory]
        [InlineData(false)] // liste vide
        [InlineData(true)]  // même titre deux fois
        public void Respond_EmptyOrDuplicateDecisions_ReturnsBadRequest(bool duplicate)
        {
            var dto = duplicate
                ? RespondDto(("A", ApplicationStatus.Enrolled), ("A", ApplicationStatus.Enrolled))
                : RespondDto();

            var result = _sut.Respond(Code, dto);

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            _userProgramInterface.Verify(x => x.GetEnrollments(It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        }

        // Apply
        [Theory]
        [InlineData(null)]      // l'étudiant postule lui-même
        [InlineData("STAFF-1")] // saisi par le personnel
        public void Apply_ValidTitles_AddsPendingApplications_WithAppliedByCode(string? appliedBy)
        {
            GivenKnownPrograms("A", "B");
            GivenStudentPrograms();
            List<UserProgramEnrollment>? added = null;
            _userProgramInterface.Setup(x => x.AddApplications(It.IsAny<List<UserProgramEnrollment>>()))
                .Callback<List<UserProgramEnrollment>>(l => added = l);

            var result = _sut.Apply(Code, appliedBy, new[] { "A", "B" });

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            added.Should().NotBeNull();
            added!.Should().HaveCount(2).And.OnlyContain(e =>
                e.Status == ApplicationStatus.Pending && e.PermanentCode == Code && e.AppliedByCode == appliedBy);
        }

        [Fact]
        public void Apply_MoreThanMaxTitles_ReturnsBadRequest()
        {
            GivenKnownPrograms("A", "B", "C", "D");

            var result = _sut.Apply(Code, null, new[] { "A", "B", "C", "D" });

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            VerifyNothingAdded();
        }

        [Theory]
        [InlineData(false)] // liste vide
        [InlineData(true)]  // doublon
        public void Apply_EmptyOrDuplicateTitles_ReturnsBadRequest(bool duplicate)
        {
            var titles = duplicate ? new[] { "A", "A" } : Array.Empty<string>();

            var result = _sut.Apply(Code, null, titles);

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            VerifyNothingAdded();
        }

        // Tout ou rien : un seul titre inconnu annule toute la demande
        [Fact]
        public void Apply_OneUnknownTitle_ReturnsBadRequest_AndAddsNothing()
        {
            GivenKnownPrograms("A");

            var result = _sut.Apply(Code, null, new[] { "A", "Z" });

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            VerifyNothingAdded();
        }

        // Régression : la clé (code, titre) interdit de postuler deux fois, même après un refus
        [Fact]
        public void Apply_ProgramAlreadyAppliedEvenIfRefused_ReturnsConflict()
        {
            GivenKnownPrograms("A");
            GivenStudentPrograms(Prog("A", ApplicationStatus.Refused));

            var result = _sut.Apply(Code, null, new[] { "A" });

            result.Outcome.Should().Be(ReviewOutcome.Conflict);
            VerifyNothingAdded();
        }

        [Fact]
        public void Apply_WouldExceedLimitWithLivingApplications_ReturnsBadRequest()
        {
            GivenKnownPrograms("A", "B");
            GivenStudentPrograms(Prog("X", ApplicationStatus.Pending), Prog("Y", ApplicationStatus.Accepted));

            var result = _sut.Apply(Code, null, new[] { "A", "B" });

            result.Outcome.Should().Be(ReviewOutcome.BadRequest);
            VerifyNothingAdded();
        }

        [Fact]
        public void Apply_RefusedAndDeclinedDoNotCountTowardLimit()
        {
            GivenKnownPrograms("A", "B");
            GivenStudentPrograms(
                Prog("X", ApplicationStatus.Refused),
                Prog("Y", ApplicationStatus.Declined),
                Prog("Z", ApplicationStatus.Pending));

            var result = _sut.Apply(Code, null, new[] { "A", "B" }); // 1 vivante + 2 nouvelles = 3

            result.Outcome.Should().Be(ReviewOutcome.Ok);
            _userProgramInterface.Verify(x => x.AddApplications(It.IsAny<List<UserProgramEnrollment>>()), Times.Once);
        }
    }
}
