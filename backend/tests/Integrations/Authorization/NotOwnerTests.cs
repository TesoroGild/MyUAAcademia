using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using System.Net;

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
    }
}