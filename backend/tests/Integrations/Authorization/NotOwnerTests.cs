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
    public class NotOwnerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly Mock<IUserProgramInterface> _userProgramInterfaceMock = new();

        public NotOwnerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IUserProgramInterface>(_ => _userProgramInterfaceMock.Object);
                });
            }).CreateClient();

            // étudiant actif : la phase ne doit jamais masquer le contrôle du propriétaire
            _userProgramInterfaceMock.Setup(x => x.GetStudentPrograms("STU-1"))
                .Returns(new List<ProgEnrFinDto> { new() { Title = "P", Status = ApplicationStatus.Enrolled } });
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/Bill/bills/STU-2")]
        [InlineData("/api/Bulletin/bulletin/STU-2")]
        [InlineData("/api/UserCourse/student-courses/STU-2")]
        [InlineData("/api/User/students/STU-2")]
        [InlineData("/api/User/files/STU-2")]
        [InlineData("/api/User/files/STU-2/id.pdf/view")]
        public async Task Student_ReadingAnotherStudentsData_Returns403_NotOwner(string url)
        {
            var response = await _client.SendAsync(TestRequests.Create(HttpMethod.Get, url, "Student", code: "STU-1"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("\"code\":\"NOT_OWNER\"");
        }

        // Régression : ces routes lisaient le code dans le corps sans vérifier qu'il appartient à l'étudiant connecté
        [Theory]
        [Trait("Category", "Security")]
        [InlineData("PUT", "/api/User/students", "{\"permanentCode\":\"STU-2\",\"phoneNumber\":\"+15140000000\"}")]
        [InlineData("PUT", "/api/Bill/pay", "{\"permanentCode\":\"STU-2\",\"sessionStudy\":\"Hiver\",\"yearStudy\":\"2026\",\"amountPaid\":100}")]
        [InlineData("POST", "/api/UserCourse/students-courses", "{\"permanentCodes\":[\"STU-2\"],\"programTitle\":\"P\",\"cCourseIdsToAdd\":[1],\"cCourseIdsToDrop\":[]}")]
        [InlineData("POST", "/api/UserCourse/students-courses", "{\"permanentCodes\":[\"STU-1\",\"STU-2\"],\"programTitle\":\"P\",\"cCourseIdsToAdd\":[1],\"cCourseIdsToDrop\":[]}")]
        [InlineData("POST", "/api/ClasseCourse/student-session-courses", "{\"permanentCode\":\"STU-2\",\"sessionCourse\":\"Hiver\",\"yearCourse\":\"2026\"}")]
        [InlineData("POST", "/api/Bulletin/course-mention", "{\"permanentCode\":\"STU-2\",\"sigle\":\"INF101\"}")]
        public async Task Student_ActingOnAnotherStudentsCodeInTheBody_Returns403_NotOwner(string method, string url, string json)
        {
            var req = TestRequests.Create(new HttpMethod(method), url, "Student", code: "STU-1");
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _client.SendAsync(req);
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("\"code\":\"NOT_OWNER\"");
        }
    }
}