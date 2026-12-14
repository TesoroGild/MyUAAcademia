using FluentAssertions;
using integrations.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace integrations.Controllers
{
    public class UserControllerTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
    {
        private readonly HttpClient _client;
        private readonly Mock<IUserProgramInterface> _userProgramInterfaceMock = new();
        private readonly Mock<IEmployeeInterface> _employeeInterfaceMock = new();
        private readonly Mock<IFileService> _fileServiceMock = new();
        private readonly Mock<IUserInterface> _userInterfaceMock = new();
        private readonly Mock<IProgramInterface> _programInterfaceMock = new();
        private readonly Mock<IAuthService> _authServiceMock = new();
        private readonly Mock<IDbContextTransaction> _transactionMock = new();
        private readonly List<string> _tempFiles = new();

        private Users? _createdUser;
        private List<UserProgramEnrollment>? _applications;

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
                    services.AddScoped<IProgramInterface>(_ => _programInterfaceMock.Object);
                    services.AddScoped<IAuthService>(_ => _authServiceMock.Object);
                });
            }).CreateClient();

            // valeurs par défaut du scénario « tout se passe bien »
            _userInterfaceMock.Setup(x => x.BeginTransactionAsync()).ReturnsAsync(_transactionMock.Object);
            _fileServiceMock.Setup(x => x.IsAcceptable(It.IsAny<IFormFile>())).Returns(true);
            _authServiceMock.Setup(x => x.HashPassword(It.IsAny<string>(), It.IsAny<string>())).Returns("hashed");
            _userInterfaceMock.Setup(x => x.CreateStudent(It.IsAny<Users>()))
                .Callback<Users>(u => _createdUser = u)
                .Returns((Users u) => u);
            _userProgramInterfaceMock.Setup(x => x.GetStudentPrograms(It.IsAny<string>()))
                .Returns(new List<ProgEnrFinDto>());
            _userProgramInterfaceMock.Setup(x => x.AddApplications(It.IsAny<List<UserProgramEnrollment>>()))
                .Callback<List<UserProgramEnrollment>>(l => _applications = l);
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

        private void GivenKnownPrograms(params string[] titles) =>
            _programInterfaceMock.Setup(x => x.GetPrograms(It.IsAny<List<string>>()))
                .Returns((List<string> requested) => titles.Intersect(requested).Select(t => new Programs { Title = t }).ToList());

        private static MultipartFormDataContent StudentForm(string? password, string[]? titles = null,
            string userRole = "Student", bool withFirstName = true, string birthDay = "2000-06-15")
        {
            var form = new MultipartFormDataContent
        {
            { new StringContent("Dupont"), "LastName" },
            { new StringContent("marie@example.com"), "PersonalEmail" },
            { new StringContent("Canadienne"), "Nationality" },
            { new StringContent("F"), "Sexe" },
            { new StringContent(birthDay), "BirthDay" },
            { new StringContent("1 rue Principale"), "StreetAddress" },
            { new StringContent(userRole), "UserRole" },
        };
            if (withFirstName) form.Add(new StringContent("Marie"), "FirstName");
            if (password != null) form.Add(new StringContent(password), "Password");
            foreach (var t in titles ?? []) form.Add(new StringContent(t), "ProgramTitle");
            return form;
        }

        private const string ValidPassword = "Motdepasse-2026!x";

        private Task<HttpResponseMessage> PostStudent(MultipartFormDataContent form, string? role = null, string? code = null)
        {
            var req = role == null
                ? new HttpRequestMessage(HttpMethod.Post, "/api/User/student")
                : Req(HttpMethod.Post, "/api/User/student", role, code: code);
            req.Content = form;
            return _client.SendAsync(req);
        }

        private void VerifyNoStudentCreated() =>
            _userInterfaceMock.Verify(x => x.CreateStudent(It.IsAny<Users>()), Times.Never);

        private void VerifyNoApplicationAdded() =>
            _userProgramInterfaceMock.Verify(x => x.AddApplications(It.IsAny<List<UserProgramEnrollment>>()), Times.Never);

        private static HttpRequestMessage Req(HttpMethod m, string url, string role, bool demo = false, string? code = null)
            => TestRequests.Create(m, url, role, demo, code);

        private SStudentEltToUpdate? _profileUpdate;

        private void GivenProfileUpdate()
        {
            _userInterfaceMock.Setup(x => x.StudentExists("STU-1")).Returns(true);
            _userInterfaceMock.Setup(x => x.UpdateStudentProfile(It.IsAny<SStudentEltToUpdate>()))
                .Callback<SStudentEltToUpdate>(e => _profileUpdate = e)
                .Returns((SStudentEltToUpdate e) => new Users { PermanentCode = e.PermanentCode, Pwd = e.Pwd ?? "old-hash", UserRole = UserRole.Student });
        }

        private Task<HttpResponseMessage> PutProfile(object body, string role = "Student", string code = "STU-1", bool demo = false)
        {
            var req = Req(HttpMethod.Put, "/api/User/students", role, demo, code);
            req.Content = JsonContent.Create(body);
            return _client.SendAsync(req);
        }

        private void VerifyProfileNotUpdated() =>
            _userInterfaceMock.Verify(x => x.UpdateStudentProfile(It.IsAny<SStudentEltToUpdate>()), Times.Never);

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

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/pending-counts", "Admin"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("\"students\":2");
            body.Should().NotContain("employees");   // plus de validation des employés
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

        // ── Format commun des réponses (voir claude/inventaire_erreurs_back.md) ──

        private static async Task<JsonElement> BodyOf(HttpResponseMessage response) =>
            await response.Content.ReadFromJsonAsync<JsonElement>();

        [Fact]
        public async Task GetStudent_Unknown_Returns404_WithAMessage()
        {
            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/students/GONE-1", "Admin"));

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            var body = await BodyOf(response);
            body.GetProperty("success").GetBoolean().Should().BeFalse();
            body.GetProperty("message").GetString().Should().Be("Étudiant introuvable.");
        }

        // « n'existe pas » : 404 (la requête est correcte, l'élément est introuvable), et non plus 400
        [Fact]
        public async Task UpdateProfile_UnknownStudent_Returns404()
        {
            var response = await _client.SendAsync(WithJson(Req(HttpMethod.Put, "/api/User/students", "Admin", code: "ADM-1"),
                "{\"permanentCode\":\"GONE-1\",\"lastName\":\"Chan\"}"));

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await BodyOf(response)).GetProperty("message").GetString().Should().Be("Étudiant introuvable.");
        }

        [Fact]
        public async Task DeleteStudent_Existing_ConfirmsInTheCommonFormat()
        {
            _userInterfaceMock.Setup(x => x.StudentExists("STU-1")).Returns(true);

            var response = await _client.SendAsync(Req(HttpMethod.Delete, "/api/User/delete/STU-1", "Admin", code: "ADM-1"));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await BodyOf(response);
            body.GetProperty("success").GetBoolean().Should().BeTrue();
            body.GetProperty("message").GetString().Should().Be("Étudiant supprimé.");
            _userInterfaceMock.Verify(x => x.DeleteStudentTest("STU-1"), Times.Once);
        }

        [Fact]
        public async Task DeleteStudent_Unknown_Returns404_AndDeletesNothing()
        {
            var response = await _client.SendAsync(Req(HttpMethod.Delete, "/api/User/delete/GONE-1", "Admin", code: "ADM-1"));

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            _userInterfaceMock.Verify(x => x.DeleteStudentTest(It.IsAny<string>()), Times.Never);
        }

        private static HttpRequestMessage WithJson(HttpRequestMessage req, string json)
        {
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");
            return req;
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

        // ── Admission publique (anonyme) ─────────────────────────────────────────

        // Régression : l'admission sans programme recevait un 400 (ProgramTitle implicitement obligatoire)
        [Fact]
        public async Task CreateStudent_Anonymous_WithPasswordAndNoProgram_Returns200_WithMinimalDto()
        {
            var response = await PostStudent(StudentForm(ValidPassword));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            using var doc = JsonDocument.Parse(body);
            doc.RootElement.EnumerateObject().Select(p => p.Name).Should()
                .BeEquivalentTo(new[] { "permanentCode", "firstName", "lastName", "personalEmail" });
            _createdUser!.Pwd.Should().Be("hashed");
            VerifyNoApplicationAdded();
        }

        [Fact]
        public async Task CreateStudent_Anonymous_WithTwoPrograms_AddsPendingApplications_WithoutAppliedBy()
        {
            GivenKnownPrograms("A", "B");

            var response = await PostStudent(StudentForm(ValidPassword, new[] { "A", "B" }));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _applications.Should().NotBeNull();
            _applications!.Should().HaveCount(2).And.OnlyContain(e =>
                e.Status == ApplicationStatus.Pending && e.AppliedByCode == null && e.PermanentCode == _createdUser!.PermanentCode);
        }

        [Fact]
        public async Task CreateStudent_Anonymous_WithoutPassword_Returns400_AndCreatesNothing()
        {
            var response = await PostStudent(StudentForm(password: null));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: body);
            body.Should().Contain("Mot de passe requis.");
            VerifyNoStudentCreated();
        }

        [Fact]
        public async Task CreateStudent_WeakPassword_Returns400_AndCreatesNothing()
        {
            var response = await PostStudent(StudentForm("Ab1!"));

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: await response.Content.ReadAsStringAsync());
            VerifyNoStudentCreated();
        }

        // Sécurité : le rôle envoyé par le client est ignoré, le compte créé est toujours Student
        [Fact]
        [Trait("Category", "Security")]
        public async Task CreateStudent_RoleSentInTheForm_IsIgnored()
        {
            var response = await PostStudent(StudentForm(ValidPassword, userRole: "Admin"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _createdUser!.UserRole.Should().Be(UserRole.Student);
        }

        // ── Création par le personnel ────────────────────────────────────────────

        [Fact]
        public async Task CreateStudent_Staff_WithoutPassword_GeneratesPolicyValidPassword_AndRecordsStaffCode()
        {
            GivenKnownPrograms("A");

            var response = await PostStudent(StudentForm(password: null, titles: new[] { "A" }), "Admin", "STAFF-9");

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _authServiceMock.Verify(x => x.HashPassword(It.IsAny<string>(), It.Is<string>(p => PasswordPolicy.IsValid(p))), Times.Once);
            _applications!.Should().ContainSingle().Which.AppliedByCode.Should().Be("STAFF-9");
        }

        // ── Refus : rien ne doit être créé ───────────────────────────────────────

        [Fact]
        public async Task CreateStudent_UnknownProgramTitle_Returns400_AndCreatesNothing()
        {
            GivenKnownPrograms("A");

            var response = await PostStudent(StudentForm(ValidPassword, new[] { "A", "Z" }));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: body);
            body.Should().Contain("Programme inconnu.");
            VerifyNoStudentCreated();
            VerifyNoApplicationAdded();
        }

        [Fact]
        public async Task CreateStudent_MoreThanThreePrograms_Returns400_AndCreatesNothing()
        {
            GivenKnownPrograms("A", "B", "C", "D");

            var response = await PostStudent(StudentForm(ValidPassword, new[] { "A", "B", "C", "D" }));

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: await response.Content.ReadAsStringAsync());
            VerifyNoStudentCreated();
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task CreateStudent_RefusedUpload_Returns400_AndCreatesNothing()
        {
            _fileServiceMock.Setup(x => x.IsAcceptable(It.Is<IFormFile>(f => f.FileName.EndsWith(".exe")))).Returns(false);
            var form = StudentForm(ValidPassword);
            form.Add(new ByteArrayContent(new byte[] { 1 }), "IdentityProof", "id.exe");

            var response = await PostStudent(form);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: await response.Content.ReadAsStringAsync());
            VerifyNoStudentCreated();
            _fileServiceMock.Verify(x => x.SaveFileAsync(It.IsAny<IFormFile>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task CreateStudent_StudentAlreadyExists_Returns409_AndCreatesNothing()
        {
            _userInterfaceMock.Setup(x => x.StudentExists(It.IsAny<string>())).Returns(true);

            var response = await PostStudent(StudentForm(ValidPassword));

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);   // conflit avec l'existant, pas une donnée invalide
            VerifyNoStudentCreated();
        }

        [Fact]
        public async Task CreateStudent_MissingRequiredField_Returns400_InStandardErrorFormat()
        {
            var response = await PostStudent(StudentForm(ValidPassword, withFirstName: false));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: body);
            body.Should().Contain("\"success\":false").And.Contain("errors");
            VerifyNoStudentCreated();
        }

        [Fact]
        public async Task CreateStudent_RepositoryFails_Returns500_AndAddsNoApplication()
        {
            GivenKnownPrograms("A");
            _userInterfaceMock.Setup(x => x.CreateStudent(It.IsAny<Users>())).Returns((Users?)null);

            var response = await PostStudent(StudentForm(ValidPassword, new[] { "A" }));

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            VerifyNoApplicationAdded();
        }

        // ── Rôles ────────────────────────────────────────────────────────────────

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("Student")]
        [InlineData("Professor")]
        [InlineData("Cashier")]
        public async Task CreateStudent_LoggedInNonStaff_Returns403_AndCreatesNothing(string role)
        {
            var response = await PostStudent(StudentForm(ValidPassword), role, "SOMEONE-1");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("FORBIDDEN_ROLE");
            VerifyNoStudentCreated();
        }

        [Theory]
        [InlineData("{\"permanentCode\":\"STU-1\",\"phoneNumber\":\"514-555-0123\"}")]
        [InlineData("{\"permanentCode\":\"STU-1\",\"phoneNumber\":\"+0123456789\"}")]
        [InlineData("{\"permanentCode\":\"STU-1\",\"nas\":12}")]
        public async Task UpdateProfile_InvalidPhoneOrNas_Returns400_AndChangesNothing(string json)
        {
            GivenProfileUpdate();
            var req = Req(HttpMethod.Put, "/api/User/students", "Student", code: "STU-1");
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _client.SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: await response.Content.ReadAsStringAsync());
            VerifyProfileNotUpdated();
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task UpdateProfile_StudentChangesOwnPassword_IsStoredHashed_AndHashIsNeverReturned()
        {
            GivenProfileUpdate();

            var response = await PutProfile(new { permanentCode = "STU-1", pwd = ValidPassword });
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            _profileUpdate!.Pwd.Should().Be("hashed");
            _authServiceMock.Verify(x => x.HashPassword("STU-1", ValidPassword), Times.Once);
            body.Should().NotContain("hashed");
        }

        [Fact]
        public async Task UpdateProfile_WeakPassword_Returns400_AndChangesNothing()
        {
            GivenProfileUpdate();

            var response = await PutProfile(new { permanentCode = "STU-1", pwd = "court" });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            VerifyProfileNotUpdated();
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task UpdateProfile_StaffSettingAStudentsPassword_Returns403_AndChangesNothing()
        {
            GivenProfileUpdate();

            var response = await PutProfile(new { permanentCode = "STU-1", pwd = ValidPassword }, role: "Admin", code: "ADMIN-1");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("FORBIDDEN_ROLE");
            VerifyProfileNotUpdated();
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task UpdateProfile_DemoStudentChangingPassword_Returns403_AndChangesNothing()
        {
            GivenProfileUpdate();

            var response = await PutProfile(new { permanentCode = "STU-1", pwd = ValidPassword }, demo: true);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("DEMO_ACCOUNT");
            VerifyProfileNotUpdated();
        }

        // Régression : un champ absent écrasait la donnée (Nas à 0)
        [Fact]
        public async Task UpdateProfile_PhoneOnly_DoesNotTouchPasswordOrNas()
        {
            GivenProfileUpdate();

            var response = await PutProfile(new { permanentCode = "STU-1", phoneNumber = "+15140000000" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _profileUpdate!.Nas.Should().BeNull();
            _profileUpdate.Pwd.Should().BeNull();
            _authServiceMock.Verify(x => x.HashPassword(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }


        // ── Identité (spec « modification des profils », §1) ───────────────────

        private void GivenCurrentStudent()
        {
            GivenProfileUpdate();
            _userInterfaceMock.Setup(x => x.GetUser("STU-1")).Returns(new Users
            {
                PermanentCode = "STU-1",
                FirstName = "Wei",
                LastName = "Chen",
                BirthDay = new DateOnly(2001, 4, 17),
                Sexe = 'M',
                Nationality = "Canadienne",
                LegalStatus = LegalStatus.Citizen,
                ProfessionalEmail = "wei.chen@myua.ca",
                UserRole = UserRole.Student
            });
            _userInterfaceMock.Setup(x => x.UpdateStudentProfile(It.IsAny<SStudentEltToUpdate>()))
                .Callback<SStudentEltToUpdate>(e => _profileUpdate = e)
                .Returns((SStudentEltToUpdate e) => new Users
                {
                    PermanentCode = e.PermanentCode,
                    LastName = e.LastName ?? "Chen",
                    ProfessionalEmail = e.NewProfessionalEmail ?? "wei.chen@myua.ca",
                    UserRole = UserRole.Student
                });
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task UpdateProfile_StudentChangesLastName_Returns403_NothingSaved()
        {
            GivenCurrentStudent();

            var response = await PutProfile(new { permanentCode = "STU-1", lastName = "Chan" });

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("FORBIDDEN_ROLE");
            VerifyProfileNotUpdated();
        }

        // Valeurs identiques à celles en base : tolérées et non écrites ; les coordonnées passent
        [Fact]
        public async Task UpdateProfile_StudentSendsUnchangedIdentity_IsIgnored()
        {
            GivenCurrentStudent();

            var response = await PutProfile(new
            {
                permanentCode = "STU-1",
                firstName = "Wei",
                lastName = "Chen ",
                birthDay = "2001-04-17",
                sexe = "M",
                phoneNumber = "+33612345678",
                streetAddress = "2 rue B",
                personalEmail = "wei.chen@example.com"
            });

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _profileUpdate!.LastName.Should().BeNull();
            _profileUpdate.BirthDay.Should().BeNull();
            _profileUpdate.NewProfessionalEmail.Should().BeNull();
            _profileUpdate.PhoneNumber.Should().Be("+33612345678");
            _profileUpdate.StreetAddress.Should().Be("2 rue B");
            _profileUpdate.PersonalEmail.Should().Be("wei.chen@example.com");
        }

        // Correction du nom : le courriel professionnel suit le nom, le code permanent ne change pas
        [Fact]
        public async Task UpdateProfile_DirectorCorrectsLastName_RegeneratesProfessionalEmail()
        {
            GivenCurrentStudent();

            var response = await PutProfile(new { permanentCode = "STU-1", lastName = "Chan" }, role: "Director", code: "DIR-1");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            _profileUpdate!.PermanentCode.Should().Be("STU-1");
            _profileUpdate.LastName.Should().Be("Chan");
            _profileUpdate.NewProfessionalEmail.Should().Be("wei.chan@myua.ca");
            body.Should().Contain("wei.chan@myua.ca");
        }

        [Fact]
        public async Task UpdateProfile_CorrectedName_EmailTaken_AddsASuffix()
        {
            GivenCurrentStudent();
            _userInterfaceMock.Setup(x => x.ProfessionalEmailExists("wei.chan@myua.ca")).Returns(true);

            var response = await PutProfile(new { permanentCode = "STU-1", lastName = "Chan" }, role: "Admin", code: "ADM-1");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            _profileUpdate!.NewProfessionalEmail.Should().Be("wei.chan2@myua.ca");
        }

        // Le courriel professionnel ne se modifie jamais directement
        [Fact]
        [Trait("Category", "Security")]
        public async Task UpdateProfile_ProfessionalEmailInBody_IsIgnored()
        {
            GivenCurrentStudent();

            var response = await PutProfile(new { permanentCode = "STU-1", professionalEmail = "boss@myua.ca", newProfessionalEmail = "boss@myua.ca" });

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            _profileUpdate!.NewProfessionalEmail.Should().BeNull();
        }

        [Theory]
        [InlineData("{\"permanentCode\":\"STU-1\",\"birthDay\":\"2015-01-01\"}")]         // 11 ans
        [InlineData("{\"permanentCode\":\"STU-1\",\"birthDay\":\"2099-01-01\"}")]         // dans le futur
        [InlineData("{\"permanentCode\":\"STU-1\",\"sexe\":\"X\"}")]
        [InlineData("{\"permanentCode\":\"STU-1\",\"legalStatus\":\"Tourist\"}")]
        [InlineData("{\"permanentCode\":\"STU-1\",\"personalEmail\":\"pas-un-courriel\"}")]
        public async Task UpdateProfile_InvalidIdentityValue_Returns400(string json)
        {
            GivenCurrentStudent();
            var req = Req(HttpMethod.Put, "/api/User/students", "Director", code: "DIR-1");
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _client.SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: await response.Content.ReadAsStringAsync());
            VerifyProfileNotUpdated();
        }

        // Mêmes bornes d'âge à la création
        [Fact]
        public async Task CreateStudent_TooYoung_Returns400_NoStudentCreated()
        {
            var response = await PostStudent(StudentForm(ValidPassword, birthDay: "2015-01-01"));

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            VerifyNoStudentCreated();
        }

        [Fact]
        public async Task CreateStudent_EmailTaken_GetsASuffix()
        {
            _userInterfaceMock.Setup(x => x.ProfessionalEmailExists("marie.dupont@myua.ca")).Returns(true);

            var response = await PostStudent(StudentForm(ValidPassword));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _createdUser!.ProfessionalEmail.Should().Be("marie.dupont2@myua.ca");
        }


        // ── Création d'étudiant : tout ou rien ─────────────────────────────────

        private static MultipartFormDataContent WithIdentityProof(MultipartFormDataContent form)
        {
            var file = new ByteArrayContent([1, 2, 3]);
            file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
            form.Add(file, "IdentityProof", "identite.pdf");
            return form;
        }

        [Fact]
        public async Task CreateStudent_Success_CommitsOnce()
        {
            var response = await PostStudent(WithIdentityProof(StudentForm(ValidPassword)));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
            _transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
            _fileServiceMock.Verify(x => x.DeleteAdmissionFolder(It.IsAny<string>()), Times.Never);
        }

        // Régression : le disque échouait après la création du compte, qui restait sans documents
        [Fact]
        public async Task CreateStudent_FileWriteFails_RollsBackAndDeletesTheFolder()
        {
            _fileServiceMock.Setup(x => x.SaveFileAsync(It.IsAny<IFormFile>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new IOException("disque plein"));

            var response = await PostStudent(WithIdentityProof(StudentForm(ValidPassword)));

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            (await response.Content.ReadAsStringAsync()).Should().Contain("aucun compte");
            _transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
            _transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
            _fileServiceMock.Verify(x => x.DeleteAdmissionFolder(_createdUser!.PermanentCode), Times.Once);
        }

        [Fact]
        public async Task CreateStudent_DatabaseFails_RollsBack_NoCommit()
        {
            _userInterfaceMock.Setup(x => x.CreateStudent(It.IsAny<Users>())).Throws(new InvalidOperationException("base indisponible"));

            var response = await PostStudent(StudentForm(ValidPassword));

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            _transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
            _transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        // Les candidatures font partie du même tout ou rien
        [Fact]
        public async Task CreateStudent_ApplicationsFail_RollsBackTheAccountToo()
        {
            _userProgramInterfaceMock.Setup(x => x.AddApplications(It.IsAny<List<UserProgramEnrollment>>()))
                .Throws(new InvalidOperationException("base indisponible"));
            GivenKnownPrograms("Informatique");

            var response = await PostStudent(StudentForm(ValidPassword, ["Informatique"]));

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError, because: await response.Content.ReadAsStringAsync());
            _transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
            _transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        // ── Liste des étudiants : programmes de chaque étudiant ────────────────

        private void GivenStudentsWithPrograms()
        {
            _userInterfaceMock.Setup(x => x.GetStudents()).Returns(new List<Users>
            {
                new() { PermanentCode = "A", LastName = "Chen", UserRole = UserRole.Student },
                new() { PermanentCode = "B", LastName = "Martin", UserRole = UserRole.Student }
            });
            _userProgramInterfaceMock.Setup(x => x.GetApplicationCounts()).Returns(new Dictionary<string, ApplicationCountsDto>
            {
                ["A"] = new() { Total = 2, Pending = 1, Enrolled = 1 }
            });
            _userProgramInterfaceMock.Setup(x => x.GetStudentProgramSummaries()).Returns(new Dictionary<string, List<StudentProgramSummaryDto>>
            {
                ["A"] =
                [
                    new() { Title = "BAC-INF", Grade = Grade.Bachelor, Faculty = "Sciences", Department = "Informatique", Status = ApplicationStatus.Enrolled },
                    new() { Title = "CERT-MATH", Grade = Grade.Certificate, Faculty = "Sciences", Department = "Mathematiques", Status = ApplicationStatus.Pending }
                ]
            });
        }

        [Fact]
        public async Task GetStudents_IncludesEachStudentsPrograms_EmptyWhenNone()
        {
            GivenStudentsWithPrograms();

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/students", "Director"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("\"title\":\"BAC-INF\"").And.Contain("\"grade\":\"Bachelor\"")
                .And.Contain("\"status\":\"Enrolled\"").And.Contain("\"faculty\":\"Sciences\"");
            body.Should().MatchRegex("\"permanentCode\":\"B\".*\"programs\":\\[\\]");
            _userProgramInterfaceMock.Verify(x => x.GetStudentProgramSummaries(), Times.Once);
        }

        [Fact]
        public async Task GetStudents_FilteredByDossierStatus_KeepsPrograms()
        {
            GivenStudentsWithPrograms();

            var response = await _client.SendAsync(Req(HttpMethod.Get, "/api/User/students?dossierStatus=toProcess", "Admin"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("BAC-INF").And.Contain("CERT-MATH");
            body.Should().NotContain("\"permanentCode\":\"B\"");
        }
    }
}
