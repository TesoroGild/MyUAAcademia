using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Interfaces;
using System.Net;
using System.Net.Http.Json;
using tests.Helpers;

namespace integrations.Controllers
{
    public class UserControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly Mock<IUserProgramInterface> _userProgramInterfaceMock = new();
        private readonly Mock<IEmployeeInterface> _employeeInterfaceMock = new();

        public UserControllerTests(CustomWebApplicationFactory factory) 
        {
            _client = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IUserProgramInterface>(_ => _userProgramInterfaceMock.Object);
                    services.AddScoped<IEmployeeInterface>(_ => _employeeInterfaceMock.Object);
                });
            }).CreateClient();
        }

        private static HttpRequestMessage Req(HttpMethod m, string url, string role, bool demo = false, string? code = null)
            => TestRequests.Create(m, url, role, demo, code);

        [Theory]
        [InlineData("Admin", HttpStatusCode.OK)]
        [InlineData("Director", HttpStatusCode.OK)]
        [InlineData("Secretary", HttpStatusCode.OK)]
        [InlineData("Student", HttpStatusCode.Forbidden)]
        [InlineData("Professor", HttpStatusCode.Forbidden)]
        public async Task PendingCounts_ByRole(string role, HttpStatusCode expected)
        {
            _userProgramInterfaceMock.Setup(x => x.GetApplicationCounts())
                .Returns(new Dictionary<string, ApplicationCountsDto>());
            _employeeInterfaceMock.Setup(x => x.CountNotValidated()).Returns(0);

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/pending-counts", role));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(expected, because: body);
        }

        [Fact]
        public async Task PendingCounts_ReturnsCountsFromRules()
        {
            _userProgramInterfaceMock.Setup(x => x.GetApplicationCounts()).Returns(new Dictionary<string, ApplicationCountsDto>
            {
                ["A"] = new() { Total = 2, Pending = 2 },               // à traiter
                ["B"] = new() { Total = 2, Pending = 1, Accepted = 1 }, // à traiter
                ["C"] = new() { Total = 1, Refused = 1 }                // décidé
            });
            _employeeInterfaceMock.Setup(x => x.CountNotValidated()).Returns(3);

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/pending-counts", "Admin"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("\"students\":2").And.Contain("\"employees\":3");
        }

        [Fact]
        public async Task PendingCounts_Anonymous_Returns401()
        {
            var response = await _client.GetAsync("/api/User/pending-counts");
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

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
        }
    }
}
