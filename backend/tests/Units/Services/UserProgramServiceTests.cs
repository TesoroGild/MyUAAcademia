using AutoMapper;
using FluentAssertions;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Services;

namespace tests.Unit.Services
{
    public class UserProgramServiceTests
    {
        private readonly UserProgramService _sut;
        private readonly Mock<IUserProgramInterface> _userProgramInterface = new();
        private readonly Mock<IProgramInterface> _programInterface = new();
        private readonly Mock<IMapper> _mapper = new();

        public UserProgramServiceTests()
        {
            _sut = new UserProgramService(_userProgramInterface.Object, _programInterface.Object, _mapper.Object);
        }

        // Helper — crée un DTO vide pour chaque test
        private UserProgramEnrollmentDto NewDto() => new UserProgramEnrollmentDto();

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
    }
}
