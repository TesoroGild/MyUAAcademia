using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text;

namespace integrations.Controllers
{
    public class UserCourseControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string Body = "{\"permanentCodes\":[\"STU-1\"],\"programTitle\":\"P\",\"cCourseIdsToAdd\":[20]}";
        private readonly HttpClient _client;
        private readonly Mock<IUserCourseService> _serviceMock = new();

        public UserCourseControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
                builder.ConfigureServices(services =>
                    services.AddScoped<IUserCourseService>(_ => _serviceMock.Object))).CreateClient();
        }

        private Task<HttpResponseMessage> Post()
        {
            var req = TestRequests.Create(HttpMethod.Post, "/api/UserCourse/students-courses", "Admin");
            req.Content = new StringContent(Body, Encoding.UTF8, "application/json");
            return _client.SendAsync(req);
        }

        [Fact]
        public async Task StudentsCourses_ClosedSession_Returns409_WithTheCodeTheFrontReads()
        {
            _serviceMock.Setup(x => x.UpdateRegistrationsAsync(It.IsAny<RegistrationActor>(), It.IsAny<UsersCoursesList>()))
                .ReturnsAsync(new ReviewResult(ReviewOutcome.Conflict, "Les inscriptions pour Automne 2026 sont fermées.", "REGISTRATION_CLOSED"));

            var response = await Post();
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Conflict, because: body);
            body.Should().Contain("\"code\":\"REGISTRATION_CLOSED\"");
        }

        [Fact]
        public async Task StudentsCourses_Success_ConfirmsInTheCommonFormat()
        {
            _serviceMock.Setup(x => x.UpdateRegistrationsAsync(It.IsAny<RegistrationActor>(), It.IsAny<UsersCoursesList>()))
                .ReturnsAsync(new ReviewResult(ReviewOutcome.Ok));

            var response = await Post();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeTrue();
            body.GetProperty("message").GetString().Should().Be("Inscriptions aux cours enregistrées.");
        }

        // Un refus du service garde son code métier (le front réagit selon le code)
        [Theory]
        [InlineData(ReviewOutcome.Conflict, HttpStatusCode.Conflict)]
        [InlineData(ReviewOutcome.BadRequest, HttpStatusCode.BadRequest)]
        [InlineData(ReviewOutcome.NotFound, HttpStatusCode.NotFound)]
        public async Task StudentsCourses_Refused_KeepsTheBusinessCode(ReviewOutcome outcome, HttpStatusCode expected)
        {
            _serviceMock.Setup(x => x.UpdateRegistrationsAsync(It.IsAny<RegistrationActor>(), It.IsAny<UsersCoursesList>()))
                .ReturnsAsync(new ReviewResult(outcome, "Refusé.", "SCHEDULE_CONFLICT"));

            var response = await Post();

            response.StatusCode.Should().Be(expected);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeFalse();
            body.GetProperty("code").GetString().Should().Be("SCHEDULE_CONFLICT");
            body.GetProperty("message").GetString().Should().Be("Refusé.");
        }

        [Fact]
        public async Task StudentsCourses_PassesTheCallerAsStaffActor()
        {
            _serviceMock.Setup(x => x.UpdateRegistrationsAsync(It.IsAny<RegistrationActor>(), It.IsAny<UsersCoursesList>()))
                .ReturnsAsync(new ReviewResult(ReviewOutcome.Ok));

            await Post();

            // TestAuthHandler donne le code TEST-001 par défaut ; Post() appelle en Admin
            _serviceMock.Verify(x => x.UpdateRegistrationsAsync(
                It.Is<RegistrationActor>(a => a.IsStaff && a.Code == "TEST-001"),
                It.IsAny<UsersCoursesList>()), Times.Once);
        }
    }
}