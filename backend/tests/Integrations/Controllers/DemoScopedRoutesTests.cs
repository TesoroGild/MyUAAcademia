using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Text;

namespace integrations.Controllers
{
    // Parcours académique ouvert aux comptes démo, mais seulement sur des étudiants démo :
    // un visiteur peut inscrire, facturer et noter sans toucher aux vrais dossiers.
    public class DemoScopedRoutesTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string Real = "REAL-001";
        private readonly HttpClient _client;
        private readonly Mock<IUserInterface> _users = new();
        private readonly Mock<IUserCourseService> _registrations = new();

        public DemoScopedRoutesTests(CustomWebApplicationFactory factory)
        {
            _registrations.Setup(x => x.UpdateRegistrationsAsync(It.IsAny<RegistrationActor>(), It.IsAny<UsersCoursesList>()))
                .ReturnsAsync(new ReviewResult(ReviewOutcome.Ok, ""));

            _client = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.AddScoped<IUserInterface>(_ => _users.Object);
                services.AddScoped<IUserCourseService>(_ => _registrations.Object);
            })).CreateClient();
        }

        private const string Bill = "{\"dateOfIssue\":\"2026-09-01\",\"deadLine\":\"2026-10-01\",\"sessionStudy\":\"Automne\",\"yearStudy\":\"2026\",\"permanentCode\":\"" + Real + "\"}";

        public static TheoryData<string, string, string> Routes => new()
        {
            { "POST", "/api/Bill/bills", Bill },
            { "PUT", "/api/Bill/bills", Bill },
            { "PUT", "/api/Bill/pay", "{\"sessionStudy\":\"Automne\",\"yearStudy\":\"2026\",\"permanentCode\":\"" + Real + "\"}" },
            { "PUT", "/api/Bulletin/bulletins", "[{\"permanentCode\":\"" + Real + "\",\"grade\":80,\"sigle\":\"INF1000\"}]" },
            { "POST", "/api/UserCourse/students-courses", "{\"permanentCodes\":[\"" + Real + "\"],\"programTitle\":\"P\",\"cCourseIdsToAdd\":[20]}" },
            { "PUT", "/api/User/students", "{\"permanentCode\":\"" + Real + "\"}" },
        };

        private Task<HttpResponseMessage> Send(string method, string url, string body, bool demo)
        {
            var req = TestRequests.Create(new HttpMethod(method), url, "Admin", demo);
            req.Content = new StringContent(body, Encoding.UTF8, "application/json");
            return _client.SendAsync(req);
        }

        [Theory]
        [MemberData(nameof(Routes))]
        public async Task DemoAdmin_OnRealStudent_Returns403DemoAccount_AndDoesNothing(string method, string url, string body)
        {
            _users.Setup(x => x.AreDemoStudents(It.IsAny<IEnumerable<string?>>())).Returns(false);

            var response = await Send(method, url, body, demo: true);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("DEMO_ACCOUNT");
            _users.Verify(x => x.StudentExists(It.IsAny<string>()), Times.Never);
            _registrations.Verify(x => x.UpdateRegistrationsAsync(It.IsAny<RegistrationActor>(), It.IsAny<UsersCoursesList>()), Times.Never);
        }

        [Theory]
        [MemberData(nameof(Routes))]
        public async Task DemoAdmin_OnDemoStudent_PassesTheScopeCheck(string method, string url, string body)
        {
            _users.Setup(x => x.AreDemoStudents(It.IsAny<IEnumerable<string?>>())).Returns(true);

            var response = await Send(method, url, body, demo: true);

            response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
            _users.Verify(x => x.AreDemoStudents(It.Is<IEnumerable<string?>>(c => c.Contains(Real))), Times.Once);
        }

        [Theory]
        [MemberData(nameof(Routes))]
        public async Task RealAdmin_IsNeverScoped(string method, string url, string body)
        {
            var response = await Send(method, url, body, demo: false);

            response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
            _users.Verify(x => x.AreDemoStudents(It.IsAny<IEnumerable<string?>>()), Times.Never);
        }
    }
}
