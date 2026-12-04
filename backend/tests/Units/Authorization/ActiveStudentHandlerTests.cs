using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Moq;
using MyUAAcademiaB.Authorization;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Security.Claims;

namespace units.Authorization
{
    public class ActiveStudentHandlerTests
    {
        private readonly Mock<IUserProgramService> _service = new();
        private readonly ActiveStudentHandler _sut;

        public ActiveStudentHandlerTests() => _sut = new ActiveStudentHandler(_service.Object);

        private static AuthorizationHandlerContext Ctx(string role, string? code = "STU-1")
        {
            var claims = new List<Claim> { new(ClaimTypes.Role, role) };
            if (code != null) claims.Add(new Claim(ClaimTypes.NameIdentifier, code));
            var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
            return new AuthorizationHandlerContext(new IAuthorizationRequirement[] { new ActiveStudentRequirement() }, user, null);
        }

        [Theory]
        [InlineData(StudentPhase.None, false)]
        [InlineData(StudentPhase.Waiting, false)]
        [InlineData(StudentPhase.Choosing, false)]
        [InlineData(StudentPhase.Refused, false)]
        [InlineData(StudentPhase.Active, true)]
        public async Task Student_Succeeds_OnlyWhenPhaseIsActive(StudentPhase phase, bool expected)
        {
            _service.Setup(x => x.GetPhaseInfo("STU-1")).Returns(new PhaseInfo(phase, false));
            var ctx = Ctx(nameof(UserRole.Student));

            await _sut.HandleAsync(ctx);

            ctx.HasSucceeded.Should().Be(expected);
        }

        [Theory]
        [InlineData(nameof(UserRole.Admin))]
        [InlineData(nameof(UserRole.Director))]
        [InlineData(nameof(UserRole.Secretary))]
        [InlineData(nameof(UserRole.Professor))]
        [InlineData(nameof(UserRole.Cashier))]
        public async Task Staff_IsNeverBlocked_AndPhaseIsNotEvenChecked(string role)
        {
            var ctx = Ctx(role);

            await _sut.HandleAsync(ctx);

            ctx.HasSucceeded.Should().BeTrue();
            _service.Verify(x => x.GetPhaseInfo(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task Student_WithoutCodeClaim_Fails()
        {
            var ctx = Ctx(nameof(UserRole.Student), code: null);

            await _sut.HandleAsync(ctx);

            ctx.HasSucceeded.Should().BeFalse();
        }
    }
}