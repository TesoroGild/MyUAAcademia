using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text;

namespace integrations.Controllers
{
    public class ClasseCourseControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string Url = "/api/ClasseCourse/courses/sessions/STU-1";
        private readonly HttpClient _client;
        private readonly Mock<IClasseCourseService> _serviceMock = new();
        private readonly Mock<IClasseCourseInterface> _repoMock = new();
        private readonly Mock<IEmployeeInterface> _employeesMock = new();

        public ClasseCourseControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IClasseCourseService>(_ => _serviceMock.Object);
                    services.AddScoped<IClasseCourseInterface>(_ => _repoMock.Object);
                    services.AddScoped<IEmployeeInterface>(_ => _employeesMock.Object);
                })).CreateClient();
            _repoMock.Setup(x => x.ScheduleACourse(It.IsAny<ClassesCourses>())).Returns((ClassesCourses cc) => cc);

            // 3. ScheduleACourse_Student_Returns403 : ajouter à la fin du test
            _repoMock.Verify(x => x.ScheduleACourse(It.IsAny<ClassesCourses>()), Times.Never);
        }

        // ── Assignation d'un professeur à une séance ──

        private Task<HttpResponseMessage> AssignProf(int sessionId, string professorCode)
        {
            var req = TestRequests.Create(HttpMethod.Put, "/api/ClasseCourse/assign-prof-course", "Admin", code: "ADM-1");
            req.Content = JsonContent.Create(new { classCourseId = sessionId, professorCode });
            return _client.SendAsync(req);
        }

        private static async Task<string?> MessageOf(HttpResponseMessage r) =>
            (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString();

        // Régression : réassigner le même professeur modifie 0 ligne, ce qui donnait un 500
        [Fact]
        public async Task AssignProf_SameProfessorAgain_Returns200()
        {
            _repoMock.Setup(x => x.IsClasseExist("20")).Returns(true);
            _employeesMock.Setup(x => x.EmployeeExists("PRO-1")).Returns(true);
            _repoMock.Setup(x => x.AddProfessor(It.IsAny<ProfCCoursesIdDto>())).ReturnsAsync(0);

            var response = await AssignProf(20, "PRO-1");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await MessageOf(response)).Should().Be("Professeur assigné à la séance.");
        }

        // Régression : un professeur inconnu faisait échouer l'écriture en base (500)
        [Fact]
        public async Task AssignProf_UnknownProfessor_Returns404_AndChangesNothing()
        {
            _repoMock.Setup(x => x.IsClasseExist("20")).Returns(true);

            var response = await AssignProf(20, "GONE-1");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await MessageOf(response)).Should().Be("Professeur introuvable.");
            _repoMock.Verify(x => x.AddProfessor(It.IsAny<ProfCCoursesIdDto>()), Times.Never);
        }

        [Fact]
        public async Task AssignProf_UnknownSession_Returns404()
        {
            var response = await AssignProf(999, "PRO-1");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await MessageOf(response)).Should().Be("Séance introuvable.");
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

        private const string CopyBody = "{\"fromSession\":\"Hiver\",\"fromYear\":\"2026\",\"toSession\":\"Hiver\",\"toYear\":\"2027\"}";

        private Task<HttpResponseMessage> PostCopy(string role)
        {
            var req = TestRequests.Create(HttpMethod.Post, "/api/ClasseCourse/copy-session", role);
            req.Content = new StringContent(CopyBody, Encoding.UTF8, "application/json");
            return _client.SendAsync(req);
        }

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

        [Fact]
        public async Task CopySession_Ok_ReturnsTheCounts()
        {
            _serviceMock.Setup(x => x.CopySession(It.IsAny<RegistrationActor>(), It.IsAny<CopySessionDto>()))
                .Returns(new CopySessionResult(new ReviewResult(ReviewOutcome.Ok), 40, 2, ["INF1070 (Lundi 09:30, CS-2050)"]));

            var response = await PostCopy("Admin");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("\"copied\":40").And.Contain("\"withoutProfessor\":2").And.Contain("INF1070");
        }

        [Fact]
        public async Task CopySession_Refused_Returns409_WithTheCode()
        {
            _serviceMock.Setup(x => x.CopySession(It.IsAny<RegistrationActor>(), It.IsAny<CopySessionDto>()))
                .Returns(new CopySessionResult(new ReviewResult(ReviewOutcome.Conflict, "Closes.", "TARGET_SESSION_CLOSED"), 0, 0, []));

            var response = await PostCopy("Secretary");

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await response.Content.ReadAsStringAsync()).Should().Contain("\"code\":\"TARGET_SESSION_CLOSED\"");
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("Student")]
        [InlineData("Professor")]
        public async Task CopySession_NonStaff_Returns403(string role)
        {
            var response = await PostCopy(role);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            _serviceMock.Verify(x => x.CopySession(It.IsAny<RegistrationActor>(), It.IsAny<CopySessionDto>()), Times.Never);
        }


        private Task<HttpResponseMessage> PostProgramSession(string role, string json)
        {
            var req = TestRequests.Create(HttpMethod.Post, "/api/ClasseCourse/classes-courses-by-program-session", role);
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");
            return _client.SendAsync(req);
        }

        private const string ProgramSessionBody = "{\"programTitle\":\"P\",\"sessionCourse\":\"Hiver\",\"yearCourse\":\"2027\"}";

        [Fact]
        public async Task ProgramSession_Ok_ReturnsTheList()
        {
            _serviceMock.Setup(x => x.GetProgramSessionClassesCourses(It.IsAny<ProgramSessionDto>()))
                .Returns(new ProgramSessionCoursesResult(new ReviewResult(ReviewOutcome.Ok),
                    [new ClassesCourses { Id = 21, CourseSigle = "INF1070", ClasseName = "CS-2050", Jours = "Lundi", StartTime = "09:30", EndTime = "12:30", SessionCourse = "Hiver", YearCourse = "2027", EmployeeCode = "emp1" }]));

            var response = await PostProgramSession("Secretary", ProgramSessionBody);
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("INF1070").And.Contain("2027");
        }

        [Fact]
        public async Task ProgramSession_UnknownSession_Returns400_WithTheCode()
        {
            _serviceMock.Setup(x => x.GetProgramSessionClassesCourses(It.IsAny<ProgramSessionDto>()))
                .Returns(new ProgramSessionCoursesResult(new ReviewResult(ReviewOutcome.BadRequest, "Session inconnue.", "UNKNOWN_SESSION"), []));

            var response = await PostProgramSession("Admin", "{\"programTitle\":\"P\",\"sessionCourse\":\"Printemps\",\"yearCourse\":\"2027\"}");

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await response.Content.ReadAsStringAsync()).Should().Contain("\"code\":\"UNKNOWN_SESSION\"");
        }

        // L'ancien corps { programTitle, sessionCourse } sans année est refusé avant le service
        [Fact]
        public async Task ProgramSession_WithoutYear_Returns400()
        {
            var response = await PostProgramSession("Director", "{\"programTitle\":\"P\",\"sessionCourse\":\"Hiver\"}");

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            _serviceMock.Verify(x => x.GetProgramSessionClassesCourses(It.IsAny<ProgramSessionDto>()), Times.Never);
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("Student")]
        [InlineData("Professor")]
        public async Task ProgramSession_NonStaff_Returns403(string role)
        {
            var response = await PostProgramSession(role, ProgramSessionBody);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            _serviceMock.Verify(x => x.GetProgramSessionClassesCourses(It.IsAny<ProgramSessionDto>()), Times.Never);
        }

        private Task<HttpResponseMessage> PostSchedule(string role, string? taughtBy = "PROF-1")
        {
            _employeesMock.Setup(x => x.EmployeeExists("PROF-1")).Returns(true);
            var req = TestRequests.Create(HttpMethod.Post, "/api/ClasseCourse/classe-course", role);
            req.Content = JsonContent.Create(new
            {
                classeName = "CS-2050",
                courseSigle = "INF1070",
                jours = "Lundi",
                startTime = "09:30",
                endTime = "12:30",
                sessionCourse = "Hiver",
                yearCourse = "2027",
                employeeCode = "EMP-1",
                taughtBy
            });
            return _client.SendAsync(req);
        }

        // Régression : TaughtBy était obligatoire (400), alors qu'une séance se crée souvent avant de connaître le professeur
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task ScheduleACourse_WithoutProfessor_IsCreatedWithNoProfessor(string? taughtBy)
        {
            var response = await PostSchedule("Admin", taughtBy);

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _repoMock.Verify(x => x.ScheduleACourse(It.Is<ClassesCourses>(cc => cc.TaughtBy == null)), Times.Once);
        }

        [Fact]
        public async Task ScheduleACourse_UnknownProfessor_Returns404_AndCreatesNothing()
        {
            var response = await PostSchedule("Admin", "GONE-1");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await MessageOf(response)).Should().Be("Professeur introuvable.");
            _repoMock.Verify(x => x.ScheduleACourse(It.IsAny<ClassesCourses>()), Times.Never);
        }

        // Régression : le Director, à qui le front ouvre la page, recevait 403
        [Theory]
        [InlineData("Admin")]
        [InlineData("Director")]
        [InlineData("Secretary")]
        public async Task ScheduleACourse_AllowedRoles_Returns200(string role)
        {
            var response = await PostSchedule(role);

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task ScheduleACourse_Student_Returns403()
        {
            var response = await PostSchedule("Student");

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        // ── Lecture des séances : plus anonyme (les séances exposent des codes employés) ──

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/ClasseCourse/classe-course")]
        [InlineData("/api/ClasseCourse/classe-course/Informatique")]
        public async Task ReadSections_Anonymous_Returns401(string url)
        {
            var response = await _client.SendAsync(new HttpRequestMessage(HttpMethod.Get, url));

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/ClasseCourse/classe-course")]
        [InlineData("/api/ClasseCourse/classe-course/Informatique")]
        public async Task ReadSections_Student_Returns403(string url)
        {
            var response = await _client.SendAsync(TestRequests.Create(HttpMethod.Get, url, "Student"));

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Theory]
        [InlineData("Professor")]
        [InlineData("Secretary")]
        public async Task ReadSections_StaffOrProfessor_Returns200(string role)
        {
            _repoMock.Setup(x => x.GetClasseCourse()).Returns(new List<ClassesCourses>());
            _repoMock.Setup(x => x.GetClasseCoursesByProgram("Informatique")).Returns(new List<ClassesCourses>());

            (await _client.SendAsync(TestRequests.Create(HttpMethod.Get, "/api/ClasseCourse/classe-course", role)))
                .StatusCode.Should().Be(HttpStatusCode.OK);
            (await _client.SendAsync(TestRequests.Create(HttpMethod.Get, "/api/ClasseCourse/classe-course/Informatique", role)))
                .StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
