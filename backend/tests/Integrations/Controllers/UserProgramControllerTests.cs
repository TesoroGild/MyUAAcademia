using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Interfaces;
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
        }
    }
}