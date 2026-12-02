using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Text;

namespace integrations.Controllers
{
    public class ClasseCourseControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string Url = "/api/ClasseCourse/courses/sessions/STU-1";
        private readonly HttpClient _client;
        private readonly Mock<IClasseCourseService> _serviceMock = new();

        public ClasseCourseControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
                builder.ConfigureServices(services =>
                    services.AddScoped<IClasseCourseService>(_ => _serviceMock.Object))).CreateClient();
        }

        private Task<HttpResponseMessage> Post(string json)
        {
            var req = TestRequests.Create(HttpMethod.Post, Url, "Admin");
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");
            return _client.SendAsync(req);
        }

        private void GivenResult(AvailableCoursesResult result) =>
            _serviceMock.Setup(x => x.GetAvailableCourses(It.IsAny<RegistrationActor>(), "STU-1", It.IsAny<SessionKeyDto>()))
                .Returns(result);

        [Fact]
        public async Task AvailableCourses_Ok_ReturnsTheList()
        {
            GivenResult(new(new ReviewResult(ReviewOutcome.Ok), [new ClasseCoursesName { Id = 21, Sigle = "INF1070" }]));

            var response = await Post("{\"sessionCourse\":\"Hiver\",\"yearCourse\":\"2027\"}");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("INF1070");
        }

        [Fact]
        public async Task AvailableCourses_Closed_Returns409_WithTheCodeTheFrontReads()
        {
            GivenResult(new(new ReviewResult(ReviewOutcome.Conflict, "Fermé.", "REGISTRATION_CLOSED"), []));

            var response = await Post("{\"sessionCourse\":\"Automne\",\"yearCourse\":\"2026\"}");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Conflict, because: body);
            body.Should().Contain("\"code\":\"REGISTRATION_CLOSED\"");
        }

        // L'ancien format (booléens winter/summer/autumn, sans année) est refusé
        [Fact]
        public async Task AvailableCourses_WithoutYear_Returns400()
        {
            var response = await Post("{\"winter\":true,\"summer\":false,\"autumn\":false}");

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            _serviceMock.Verify(x => x.GetAvailableCourses(It.IsAny<RegistrationActor>(), It.IsAny<string>(), It.IsAny<SessionKeyDto>()), Times.Never);
        }
    }
}