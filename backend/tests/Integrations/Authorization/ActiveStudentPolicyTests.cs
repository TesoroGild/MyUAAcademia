using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using System.Net;
using System.Text;

namespace integrations.Authorization
{
    public class ActiveStudentPolicyTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string StudentBillsUrl = "/api/Bill/bills/STU-1";

        private readonly HttpClient _client;
        private readonly Mock<IUserProgramInterface> _userProgramInterfaceMock = new();
        private readonly Mock<IUserInterface> _userInterfaceMock = new();
        private readonly Mock<IBillInterface> _billInterfaceMock = new();

        public ActiveStudentPolicyTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IUserProgramInterface>(_ => _userProgramInterfaceMock.Object);
                    services.AddScoped<IUserInterface>(_ => _userInterfaceMock.Object);
                    services.AddScoped<IBillInterface>(_ => _billInterfaceMock.Object);
                });
            }).CreateClient();

            _userInterfaceMock.Setup(x => x.StudentExists(It.IsAny<string>())).Returns(true);
        }

        private void GivenStudentStatuses(params ApplicationStatus[] statuses) =>
            _userProgramInterfaceMock.Setup(x => x.GetStudentPrograms("STU-1"))
                .Returns(statuses.Select(s => new ProgEnrFinDto { Title = s.ToString(), Status = s }).ToList());

        private static HttpRequestMessage Req(string url, string role, string? code = null)
            => TestRequests.Create(HttpMethod.Get, url, role, code: code);

        [Theory]
        [Trait("Category", "Security")]
        [InlineData(null, "none")]
        [InlineData(ApplicationStatus.Pending, "waiting")]
        [InlineData(ApplicationStatus.Accepted, "choosing")]
        [InlineData(ApplicationStatus.Refused, "refused")]
        public async Task Student_NotActive_Returns403_WithCodeAndPhase(ApplicationStatus? status, string expectedPhase)
        {
            if (status is { } s) GivenStudentStatuses(s); else GivenStudentStatuses();

            var response = await _client.SendAsync(Req(StudentBillsUrl, "Student", "STU-1"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("\"code\":\"PHASE_NOT_ACTIVE\"").And.Contain($"\"phase\":\"{expectedPhase}\"");
            _billInterfaceMock.Verify(x => x.GetStudentBills(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task Student_Active_ReadingOwnBills_Returns200()
        {
            GivenStudentStatuses(ApplicationStatus.Enrolled);

            var response = await _client.SendAsync(Req(StudentBillsUrl, "Student", "STU-1"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Staff_IsNotBlockedByStudentPhase()
        {
            var response = await _client.SendAsync(Req(StudentBillsUrl, "Admin", "ADMIN-1"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task Anonymous_Returns401_Not403()
        {
            var response = await _client.GetAsync(StudentBillsUrl);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task WrongRole_Returns403_ForbiddenRole()
        {
            var response = await _client.SendAsync(Req(StudentBillsUrl, "Professor", "PRO-1"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("FORBIDDEN_ROLE");
        }

        // Régression : l'étudiant a été retiré des listes globales de factures.
        // Et l'ordre voulu : un étudiant non actif qui appelle un endpoint admin reçoit FORBIDDEN_ROLE, pas PHASE_NOT_ACTIVE.
        [Fact]
        [Trait("Category", "Security")]
        public async Task Student_OnGlobalBillList_Returns403_ForbiddenRole_EvenWhenNotActive()
        {
            GivenStudentStatuses(ApplicationStatus.Pending);

            var response = await _client.SendAsync(Req("/api/Bill/bills", "Student", "STU-1"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("FORBIDDEN_ROLE").And.NotContain("PHASE_NOT_ACTIVE");
            _billInterfaceMock.Verify(x => x.GetBills(), Times.Never);
        }

        // Régression : les endpoints protégés uniquement par la policy ActiveStudent laissaient passer un visiteur anonyme
        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/Bulletin/course-mention")]
        [InlineData("/api/ClasseCourse/courses/sessions/STU-1")]
        [InlineData("/api/ClasseCourse/student-courses-by-ids")]
        public async Task PolicyOnlyEndpoints_Anonymous_Return401(string url)
        {
            var response = await _client.PostAsync(url, new StringContent("{}", Encoding.UTF8, "application/json"));

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }
}