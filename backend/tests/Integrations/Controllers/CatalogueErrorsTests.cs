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
    // Salles et cours : « existe déjà » = 409, « introuvable » = 404, au format commun
    public class CatalogueErrorsTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly Mock<IClasseInterface> _rooms = new();
        private readonly Mock<ICourseInterface> _courses = new();

        public CatalogueErrorsTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.AddScoped<IClasseInterface>(_ => _rooms.Object);
                s.AddScoped<ICourseInterface>(_ => _courses.Object);
            })).CreateClient();
        }

        private Task<HttpResponseMessage> Send(HttpMethod method, string url, object body)
        {
            var req = TestRequests.Create(method, url, "Admin", code: "ADM-1");
            req.Content = JsonContent.Create(body);
            return _client.SendAsync(req);
        }

        private static async Task<string?> MessageOf(HttpResponseMessage r) =>
            (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString();

        private static readonly object Room = new { classeName = "A-101", capacity = 30, typeOfClasse = "Cours", employeeCode = "ADM-1" };

        [Fact]
        public async Task CreateRoom_AlreadyExists_Returns409()
        {
            _rooms.Setup(x => x.ClasseExists("A-101")).Returns(true);

            var response = await Send(HttpMethod.Post, "/api/Classe/classes", Room);

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await MessageOf(response)).Should().Be("La salle existe déjà.");
            _rooms.Verify(x => x.CreateClasse(It.IsAny<Classes>()), Times.Never);
        }

        [Fact]
        public async Task UpdateRoom_Unknown_Returns404()
        {
            var response = await Send(HttpMethod.Put, "/api/Classe/classes?newClasseName=A-102", Room);

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await MessageOf(response)).Should().Be("Salle introuvable.");
        }

        [Fact]
        public async Task UpdateRoom_RenameToATakenName_Returns409_NothingChanged()
        {
            _rooms.Setup(x => x.ClasseExists("A-101")).Returns(true);
            _rooms.Setup(x => x.ClasseExists("A-102")).Returns(true);

            var response = await Send(HttpMethod.Put, "/api/Classe/classes?newClasseName=A-102", new { classeName = "A-101" });

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await MessageOf(response)).Should().Be("Une salle porte déjà ce nom.");
            _rooms.Verify(x => x.UpdateClasse(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Never);
        }

        [Fact]
        public async Task UpdateRoom_ZeroCapacity_Returns400()
        {
            _rooms.Setup(x => x.ClasseExists("A-101")).Returns(true);

            var response = await Send(HttpMethod.Put, "/api/Classe/classes", new { classeName = "A-101", capacity = 0 });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await MessageOf(response)).Should().Be("La capacité doit être supérieure à 0.");
        }

        // Sans nouveau nom ni type : seule la capacité change ; le créateur envoyé dans le corps est ignoré
        [Fact]
        public async Task UpdateRoom_CapacityOnly_Returns200()
        {
            _rooms.Setup(x => x.ClasseExists("A-101")).Returns(true);
            _rooms.Setup(x => x.UpdateClasse("A-101", null, 45, null))
                .ReturnsAsync(new Classes { ClasseName = "A-101", Capacity = 45, TypeOfClasse = "Cours", EmployeeCode = "ADM-1" });

            var response = await Send(HttpMethod.Put, "/api/Classe/classes", new { classeName = "A-101", capacity = 45, employeeCode = "PIRATE" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            var room = await response.Content.ReadFromJsonAsync<JsonElement>();
            room.GetProperty("capacity").GetInt32().Should().Be(45);
            room.GetProperty("employeeCode").GetString().Should().Be("ADM-1");
        }

        [Fact]
        public async Task CreateCourse_AlreadyExists_Returns409()
        {
            _courses.Setup(x => x.CourseExists("INF1000")).Returns(true);

            var response = await Send(HttpMethod.Post, "/api/Course/courses", new
            {
                sigle = "INF1000",
                fullName = "Intro",
                price = 500,
                credits = 3,
                employeeCode = "ADM-1",
                programTitle = "Informatique"
            });

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await MessageOf(response)).Should().Be("Le cours existe déjà.");
            _courses.Verify(x => x.CreateCourse(It.IsAny<Courses>()), Times.Never);
        }
    }
}
