using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Interfaces;
using System.Net;
using MyUAAcademiaB.Models;

namespace integrations.Controllers
{
    public class UserControllerTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
    {
        private readonly HttpClient _client;
        private readonly Mock<IUserProgramInterface> _userProgramInterfaceMock = new();
        private readonly Mock<IEmployeeInterface> _employeeInterfaceMock = new();
        private readonly Mock<IFileService> _fileServiceMock = new();
        private readonly Mock<IUserInterface> _userInterfaceMock = new();
        private readonly List<string> _tempFiles = new();

        public UserControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IUserProgramInterface>(_ => _userProgramInterfaceMock.Object);
                    services.AddScoped<IEmployeeInterface>(_ => _employeeInterfaceMock.Object);
                    services.AddScoped<IFileService>(_ => _fileServiceMock.Object);
                    services.AddScoped<IUserInterface>(_ => _userInterfaceMock.Object);
                });
            }).CreateClient();
        }

        public void Dispose()
        {
            foreach (var f in _tempFiles) if (File.Exists(f)) File.Delete(f);
        }

        private string TempFile()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".bin");
            File.WriteAllText(path, "%PDF-1.4");
            _tempFiles.Add(path);
            return path;
        }

        private static HttpRequestMessage Req(HttpMethod m, string url, string role, bool demo = false, string? code = null)
            => TestRequests.Create(m, url, role, demo, code);

        [Theory]
        [InlineData("Admin", HttpStatusCode.OK)]
        [InlineData("Director", HttpStatusCode.OK)]
        [InlineData("Secretary", HttpStatusCode.OK)]
        [InlineData("Student", HttpStatusCode.Forbidden)]
        [InlineData("Professor", HttpStatusCode.Forbidden)]
        public async Task PendingCounts_ByRole(string role, HttpStatusCode expected)
        {
            _userProgramInterfaceMock.Setup(x => x.GetApplicationCounts())
                .Returns(new Dictionary<string, ApplicationCountsDto>());
            _employeeInterfaceMock.Setup(x => x.CountNotValidated()).Returns(0);

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/pending-counts", role));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(expected, because: body);
        }

        [Fact]
        public async Task PendingCounts_ReturnsCountsFromRules()
        {
            _userProgramInterfaceMock.Setup(x => x.GetApplicationCounts()).Returns(new Dictionary<string, ApplicationCountsDto>
            {
                ["A"] = new() { Total = 2, Pending = 2 },               // à traiter
                ["B"] = new() { Total = 2, Pending = 1, Accepted = 1 }, // à traiter
                ["C"] = new() { Total = 1, Refused = 1 }                // décidé
            });
            _employeeInterfaceMock.Setup(x => x.CountNotValidated()).Returns(3);

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/pending-counts", "Admin"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("\"students\":2").And.Contain("\"employees\":3");
        }

        [Fact]
        public async Task PendingCounts_Anonymous_Returns401()
        {
            var response = await _client.GetAsync("/api/User/pending-counts");
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task ViewAdmissionFile_Staff_ReturnsInlineFile_WithSecurityHeaders()
        {
            _fileServiceMock.Setup(x => x.GetAdmissionFilePath("STU-1", "id.pdf")).Returns(TempFile());

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/files/STU-1/id.pdf/view", "Admin"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            response.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
            response.Content.Headers.GetValues("Content-Disposition").Should().Contain("inline");
            response.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");
        }

        [Theory]
        [InlineData("a.pdf", "application/pdf")]
        [InlineData("a.PDF", "application/pdf")]
        [InlineData("a.jpg", "image/jpeg")]
        [InlineData("a.jpeg", "image/jpeg")]
        [InlineData("a.png", "image/png")]
        public async Task ViewAdmissionFile_ReturnsContentTypeFromExtension(string fileName, string expectedType)
        {
            _fileServiceMock.Setup(x => x.GetAdmissionFilePath("STU-1", fileName)).Returns(TempFile());

            var response = await _client.SendAsync(Req(HttpMethod.Get, $"/api/User/files/STU-1/{fileName}/view", "Admin"));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentType!.MediaType.Should().Be(expectedType);
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("x.exe")]
        [InlineData("appsettings.json")]
        [InlineData("notes.txt")]
        public async Task ViewAdmissionFile_UnsupportedExtension_Returns415_WithoutTouchingTheDisk(string fileName)
        {
            var response = await _client.SendAsync(Req(HttpMethod.Get, $"/api/User/files/STU-1/{fileName}/view", "Admin"));

            response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
            _fileServiceMock.Verify(x => x.GetAdmissionFilePath(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task ViewAdmissionFile_UnknownFile_Returns404()
        {
            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/files/STU-1/absent.pdf/view", "Admin"));

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await response.Content.ReadAsStringAsync()).Should().Contain("Document introuvable.");
        }

        [Fact]
        public async Task ViewAdmissionFile_StudentOwner_Returns200_InAnyPhase()
        {
            _fileServiceMock.Setup(x => x.GetAdmissionFilePath("STU-1", "id.pdf")).Returns(TempFile());

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/files/STU-1/id.pdf/view", "Student", code: "STU-1"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task ViewAdmissionFile_Anonymous_Returns401()
        {
            var response = await _client.GetAsync("/api/User/files/STU-1/id.pdf/view");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Theory]
        [InlineData("Professor")]
        [InlineData("Cashier")]
        public async Task ViewAdmissionFile_NonAuthorizedRole_Returns403(string role)
        {
            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/files/STU-1/id.pdf/view", role));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("FORBIDDEN_ROLE");
        }

        // Régression : la liste renvoie des routes d'aperçu, plus des chemins directs vers /Uploads
        [Fact]
        public async Task GetAdmissionFiles_ReturnsViewUrls_NotStaticUploadPaths()
        {
            _userInterfaceMock.Setup(x => x.StudentExists("STU-1")).Returns(true);
            _fileServiceMock.Setup(x => x.GetFiles("STU-1", "StudentsAdmission")).Returns(new List<FilesDto>
            {
                new() { FileName = "Preuve d'identité.pdf", Url = "~/Uploads/StudentsAdmission/STU-1/Preuve d'identité.pdf" }
            });

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/files/STU-1", "Admin"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("/api/User/files/STU-1/").And.Contain("/view").And.NotContain("Uploads");
        }
    }
}
