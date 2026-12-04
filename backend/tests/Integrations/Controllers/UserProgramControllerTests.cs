using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Net.Http.Json;

namespace integrations.Controllers
{
    public class UserProgramControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly Mock<IUserProgramInterface> _userProgramInterfaceMock = new();

        public UserProgramControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IUserProgramInterface>(_ => _userProgramInterfaceMock.Object);
                });
            }).CreateClient();
        }

        private static HttpRequestMessage Req(HttpMethod m, string url, string role, bool demo = false, string? code = null)
            => TestRequests.Create(m, url, role, demo, code);

        [Fact]
        public async Task Review_DemoAdminOnRealStudent_Returns403WithDemoCode()
        {
            _userProgramInterfaceMock.Setup(x => x.IsDemoStudent("REAL-001")).Returns(false);

            var req = Req(HttpMethod.Post, "/api/UserProgram/applications/review", "Admin", demo: true);
            req.Content = JsonContent.Create(new
            {
                permanentCode = "REAL-001",
                decisions = new[] { new { title = "DEMO-INF", status = "Accepted" } }
            });

            var response = await _client.SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("DEMO_ACCOUNT");
            _userProgramInterfaceMock.Verify(x => x.GetEnrollments(It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);
            _userProgramInterfaceMock.Verify(x => x.Save(), Times.Never);
        }

        [Fact]
        public async Task Respond_DemoStudent_Returns403()
        {
            var req = Req(HttpMethod.Post, "/api/UserProgram/applications/respond", "Student", demo: true);
            req.Content = JsonContent.Create(new
            {
                decisions = new[] { new { title = "DEMO-INF", status = "Enrolled" } }
            });

            var response = await _client.SendAsync(req);
            var body = await response.Content.ReadAsStringAsync();
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            _userProgramInterfaceMock.Verify(x => x.GetEnrollments(It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);
            _userProgramInterfaceMock.Verify(x => x.Save(), Times.Never);
            body.Should().Contain("DEMO_ACCOUNT");
        }

        [Theory]
        [InlineData("Student")]
        [InlineData("Professor")]
        public async Task CreateForStudent_ByNonStaff_Returns403(string role)
        {
            var req = Req(HttpMethod.Post, "/api/UserProgram/applications/create-for-student", role);
            req.Content = JsonContent.Create(new { permanentCode = "STU-1", titles = new[] { "DEMO-INF" } });

            var response = await _client.SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("FORBIDDEN_ROLE");
            _userProgramInterfaceMock.Verify(x => x.AddApplications(It.IsAny<List<UserProgramEnrollment>>()), Times.Never);
        }

        [Fact]
        public async Task Apply_ByEmployee_Returns403()
        {
            var req = Req(HttpMethod.Post, "/api/UserProgram/applications/apply", "Admin");
            req.Content = JsonContent.Create(new { titles = new[] { "DEMO-INF" } });

            var response = await _client.SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("FORBIDDEN_ROLE");
        }

        [Fact]
        public async Task Apply_Anonymous_Returns401()
        {
            var response = await _client.PostAsJsonAsync("/api/UserProgram/applications/apply", new { titles = new[] { "DEMO-INF" } });

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }
}