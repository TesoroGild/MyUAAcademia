using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace integrations.Controllers
{
    // Un professeur ne voit et ne note que ses propres séances ; le personnel garde l'accès complet.
    // Avant : le rôle suffisait, et un appel direct à l'API lisait ou notait n'importe quelle séance.
    [Trait("Category", "Security")]
    public class ProfessorScopeTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string Me = "PRO-1", Other = "PRO-2";
        private readonly HttpClient _client;
        private readonly Mock<IClasseCourseInterface> _sessions = new();
        private readonly Mock<IUserCourseInterface> _enrollments = new();
        private readonly Mock<IUserInterface> _users = new();
        private readonly Mock<IBulletinInterface> _bulletins = new();

        public ProfessorScopeTests(CustomWebApplicationFactory factory)
        {
            _sessions.Setup(x => x.GetProfessorCourses(It.IsAny<string>())).ReturnsAsync(new List<ClasseCoursesProgramDto>());
            _sessions.Setup(x => x.GetClassesCourses(It.Is<IEnumerable<int>>(ids => ids.Contains(10))))
                .Returns([new ClassesCourses { Id = 10, TaughtBy = Me }]);
            _sessions.Setup(x => x.GetClassesCourses(It.Is<IEnumerable<int>>(ids => ids.Contains(20))))
                .Returns([new ClassesCourses { Id = 20, TaughtBy = Other }]);
            _sessions.Setup(x => x.GetCoursesSigle(It.IsAny<List<int>>())).Returns(new List<string>());
            _enrollments.Setup(x => x.GetPermanentCodes(It.IsAny<string>())).Returns(new List<string>());
            _users.Setup(x => x.GetStudentsByCodes(It.IsAny<ICollection<string>>())).Returns(new List<UserV3Dto>());
            _bulletins.Setup(x => x.GetStudentsCourseBulletin(It.IsAny<ICollection<string>>(), It.IsAny<ICollection<string>>()))
                .Returns(new List<Bulletins>());

            // Notes : STU-1 suit la séance de Me en INF1000 ; personne ne suit Me en MAT2000
            _users.Setup(x => x.StudentExists(It.IsAny<string>())).Returns(true);
            _bulletins.Setup(x => x.CourseExists(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            _enrollments.Setup(x => x.IsTaughtBy("STU-1", "INF1000", Me)).Returns(true);

            _client = factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.AddScoped<IClasseCourseInterface>(_ => _sessions.Object);
                s.AddScoped<IUserCourseInterface>(_ => _enrollments.Object);
                s.AddScoped<IUserInterface>(_ => _users.Object);
                s.AddScoped<IBulletinInterface>(_ => _bulletins.Object);
            })).CreateClient();
        }

        private Task<HttpResponseMessage> Get(string url, string role, string code) =>
            _client.SendAsync(TestRequests.Create(HttpMethod.Get, url, role, code: code));

        private static async Task<string?> CodeOf(HttpResponseMessage r) =>
            (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

        // ── Séances d'un professeur ──

        [Fact]
        public async Task ProfessorCourses_Own_Returns200()
        {
            (await Get($"/api/ClasseCourse/professor-courses/{Me}", "Professor", Me)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task ProfessorCourses_AnotherProfessors_Returns403_AndReadsNothing()
        {
            var response = await Get($"/api/ClasseCourse/professor-courses/{Other}", "Professor", Me);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await CodeOf(response)).Should().Be("NOT_OWNER");
            _sessions.Verify(x => x.GetProfessorCourses(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task ProfessorCourses_Staff_ReadsAnyProfessor()
        {
            (await Get($"/api/ClasseCourse/professor-courses/{Other}", "Secretary", "SEC-1")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // ── Étudiants d'une séance ──

        [Fact]
        public async Task SessionStudents_OwnSession_Returns200()
        {
            (await Get("/api/User/program/10", "Professor", Me)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task SessionStudents_AnotherProfessorsSession_Returns403_AndReadsNothing()
        {
            var response = await Get("/api/User/program/20", "Professor", Me);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await CodeOf(response)).Should().Be("NOT_OWNER");
            _enrollments.Verify(x => x.GetPermanentCodes(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task SessionStudents_Staff_ReadsAnySession()
        {
            (await Get("/api/User/program/20", "Director", "DIR-1")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // ── Notes ──

        private Task<HttpResponseMessage> Grade(string role, string code, params (string Student, string Sigle)[] lines)
        {
            var req = TestRequests.Create(HttpMethod.Put, "/api/Bulletin/bulletins", role, code: code);
            req.Content = JsonContent.Create(lines.Select(l => new { permanentCode = l.Student, sigle = l.Sigle, grade = 80 }));
            return _client.SendAsync(req);
        }

        [Fact]
        public async Task Grades_OwnStudentsCourse_AreSaved()
        {
            var response = await Grade("Professor", Me, ("STU-1", "INF1000"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _bulletins.Verify(x => x.UpdateBulletins(It.Is<IEnumerable<Bulletins>>(b => b.Count() == 1)), Times.Once);
        }

        // Une seule ligne hors de ses séances : tout le lot est refusé, et la ligne est nommée
        [Fact]
        public async Task Grades_OneLineOutsideOwnSessions_RefusesTheWholeBatch()
        {
            var response = await Grade("Professor", Me, ("STU-1", "INF1000"), ("STU-1", "MAT2000"));

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("code").GetString().Should().Be("NOT_OWNER");
            body.GetProperty("message").GetString().Should().Contain("STU-1 (MAT2000)");
            _bulletins.Verify(x => x.UpdateBulletins(It.IsAny<IEnumerable<Bulletins>>()), Times.Never);
        }

        [Fact]
        public async Task Grades_Staff_AreNotLimitedToSessions()
        {
            var response = await Grade("Secretary", "SEC-1", ("STU-1", "MAT2000"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _enrollments.Verify(x => x.IsTaughtBy(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }
    }
}
