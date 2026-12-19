using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace integrations.Controllers
{
    // Saisie des notes : tout ou rien, et un refus nomme les lignes en cause
    public class BulletinControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly Mock<IUserInterface> _users = new();
        private readonly Mock<IBulletinInterface> _bulletins = new();
        private readonly Mock<IUserCourseInterface> _enrollments = new();

        public BulletinControllerTests(CustomWebApplicationFactory factory)
        {
            _users.Setup(x => x.StudentExists(It.Is<string>(c => c.StartsWith("STU-")))).Returns(true);
            _bulletins.Setup(x => x.CourseExists(It.IsAny<string>(), "INF1000")).Returns(true);
            // PRO-1 enseigne les séances de ces étudiants : seules les autres règles sont testées ici
            _enrollments.Setup(x => x.IsTaughtBy(It.IsAny<string>(), It.IsAny<string>(), "PRO-1")).Returns(true);
            _client = factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.AddScoped<IUserInterface>(_ => _users.Object);
                s.AddScoped<IBulletinInterface>(_ => _bulletins.Object);
                s.AddScoped<IUserCourseInterface>(_ => _enrollments.Object);
            })).CreateClient();
        }

        private Task<HttpResponseMessage> Put(params (string Code, string Sigle)[] lines)
        {
            var req = TestRequests.Create(HttpMethod.Put, "/api/Bulletin/bulletins", "Professor", code: "PRO-1");
            req.Content = JsonContent.Create(lines.Select(l => new { permanentCode = l.Code, sigle = l.Sigle, grade = 80 }));
            return _client.SendAsync(req);
        }

        private static async Task<JsonElement> BodyOf(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

        private void VerifyNothingSaved() =>
            _bulletins.Verify(x => x.UpdateBulletins(It.IsAny<IEnumerable<Bulletins>>()), Times.Never);

        [Fact]
        public async Task AllValid_SavesEveryLine_AndConfirms()
        {
            var response = await Put(("STU-1", "INF1000"), ("STU-2", "INF1000"));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await BodyOf(response)).GetProperty("message").GetString().Should().Be("Notes enregistrées.");
            _bulletins.Verify(x => x.UpdateBulletins(It.Is<IEnumerable<Bulletins>>(b => b.Count() == 2)), Times.Once);
        }

        // Avant : 207, les autres notes étaient enregistrées et l'erreur passait inaperçue
        [Fact]
        public async Task OneUnknownStudent_RefusesTheWholeBatch_AndNamesIt()
        {
            var response = await Put(("STU-1", "INF1000"), ("GONE-7", "INF1000"));

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            var body = await BodyOf(response);
            body.GetProperty("message").GetString().Should().Be("Étudiants introuvables : GONE-7. Aucune note n'a été enregistrée.");
            body.GetProperty("errors").GetProperty("permanentCodes")[0].GetString().Should().Be("GONE-7");
            VerifyNothingSaved();
        }

        [Fact]
        public async Task ManyUnknownStudents_MessageShowsFive_ErrorsListAll()
        {
            var response = await Put(Enumerable.Range(1, 7).Select(i => ($"GONE-{i}", "INF1000")).ToArray());

            var body = await BodyOf(response);
            body.GetProperty("message").GetString().Should().Contain("GONE-5 et 2 autres.");
            body.GetProperty("errors").GetProperty("permanentCodes").GetArrayLength().Should().Be(7);
            VerifyNothingSaved();
        }

        [Fact]
        public async Task StudentNotRegisteredInTheCourse_RefusesTheBatch_AndNamesTheLine()
        {
            var response = await Put(("STU-1", "INF1000"), ("STU-2", "MAT2000"));

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await BodyOf(response)).GetProperty("message").GetString()
                .Should().Be("Aucune inscription à ce cours pour : STU-2 (MAT2000). Aucune note n'a été enregistrée.");
            VerifyNothingSaved();
        }
    }
}
