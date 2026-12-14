using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Moq;
using MyUAAcademiaB.Controllers;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace integrations.Controllers
{
    public class AuthControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string DemoLoginUrl = "/api/Auth/demo-login";
        private const string ResetKey = "CleDeResetDeTestSuperSecrete32Caracteres!!";
        private const string ResetIssuer = "MyUA-Reset-Test";
        private const string ValidPassword = "Motdepasse-2026!x";

        private readonly CustomWebApplicationFactory _factory;
        private readonly Mock<IEmployeeInterface> _employeeInterfaceMock = new();
        private readonly Mock<IUserInterface> _userInterfaceMock = new();
        private readonly Mock<IUserProgramInterface> _userProgramInterfaceMock = new();
        private readonly Mock<IAuthService> _authServiceMock = new();
        private ResetPasswordCredentials? _updated;

        public AuthControllerTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _authServiceMock.Setup(x => x.HashPassword(It.IsAny<string>(), It.IsAny<string>())).Returns("hashed");
            _employeeInterfaceMock.Setup(x => x.UpdatePasswordAsync(It.IsAny<ResetPasswordCredentials>()))
                .Callback<ResetPasswordCredentials>(c => _updated = c).ReturnsAsync(1);
            _userInterfaceMock.Setup(x => x.UpdatePasswordAsync(It.IsAny<ResetPasswordCredentials>()))
                .Callback<ResetPasswordCredentials>(c => _updated = c).ReturnsAsync(1);
        }

        private readonly Mock<IDemoStatsInterface> _demoStatsMock = new();

        private HttpClient CreateClient(bool demoEnabled = true) =>
            _factory.WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Demo:Enabled", demoEnabled ? "true" : "false");
                builder.UseSetting("Issuer", "MyUA-Test");
                builder.UseSetting("ExpiryHours", "2");
                builder.UseSetting("ResetKey", ResetKey);
                builder.UseSetting("ResetIssuer", ResetIssuer);
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IEmployeeInterface>(_ => _employeeInterfaceMock.Object);
                    services.AddScoped<IUserInterface>(_ => _userInterfaceMock.Object);
                    services.AddScoped<IUserProgramInterface>(_ => _userProgramInterfaceMock.Object);
                    services.AddScoped<IAuthService>(_ => _authServiceMock.Object);
                    services.AddScoped<IDemoStatsInterface>(_ => _demoStatsMock.Object);
                });
            }).CreateClient();

        private static Employees DemoEmployee(string code, UserRole role, bool isDemo = true) =>
            new() { Code = code, UserRole = role, IsDemo = isDemo };

        private static Users DemoStudent(string code, bool isDemo = true) =>
            new() { PermanentCode = code, UserRole = UserRole.Student, IsDemo = isDemo };

        private static string? SessionCookie(HttpResponseMessage r) =>
            r.Headers.TryGetValues("Set-Cookie", out var v)
                ? v.FirstOrDefault(c => c.StartsWith("SESSION_ID=")) : null;

        private void VerifyNoAccountLookup()
        {
            _employeeInterfaceMock.Verify(x => x.GetEmployee(It.IsAny<string>()), Times.Never);
            _userInterfaceMock.Verify(x => x.GetUser(It.IsAny<string>()), Times.Never);
        }

        private static string? CookieOf(HttpResponseMessage r, string name) =>
            r.Headers.TryGetValues("Set-Cookie", out var v) ? v.FirstOrDefault(c => c.StartsWith(name + "=")) : null;

        private void GivenResetAccount(bool student, string code, bool isDemo)
        {
            if (student)
                _userInterfaceMock.Setup(x => x.GetUserForReset(It.IsAny<ResetCredentialsDto>()))
                    .Returns(DemoStudent(code, isDemo));
            else
                _employeeInterfaceMock.Setup(x => x.GetEmployeeForReset(It.IsAny<ResetCredentialsDto>()))
                    .Returns(DemoEmployee(code, UserRole.Professor, isDemo));
        }

        [Fact]
        public async Task DemoLogin_WhenDisabled_Returns404_AndLooksNothingUp()
        {
            var client = CreateClient(demoEnabled: false);

            var response = await client.PostAsJsonAsync(DemoLoginUrl, new { role = "admin", account = 1 });

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            SessionCookie(response).Should().BeNull();
            VerifyNoAccountLookup();
        }

        [Fact]
        public async Task DemoLogin_BlankRole_Returns400()
        {
            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "  ", account = 1 });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            VerifyNoAccountLookup();
        }

        // Liste blanche : le client ne peut jamais viser un code hors de DemoAccounts
        [Theory]
        [Trait("Category", "Security")]
        [InlineData("hacker", 1)]
        [InlineData("admin", 3)]
        [InlineData("admin", 0)]
        [InlineData("admin", -1)]
        public async Task DemoLogin_UnknownRoleOrAccount_Returns400_AndLooksNothingUp(string role, int account)
        {
            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role, account });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            SessionCookie(response).Should().BeNull();
            VerifyNoAccountLookup();
        }

        [Fact]
        public async Task DemoLogin_DemoEmployee_Returns200_WithSecureCookieCarryingIsDemoClaim()
        {
            _employeeInterfaceMock.Setup(x => x.GetEmployee("DEMO-ADM-002"))
                .Returns(DemoEmployee("DEMO-ADM-002", UserRole.Admin));

            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "admin", account = 2 });

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            var cookie = SessionCookie(response);
            cookie.Should().NotBeNull();
            cookie!.ToLowerInvariant().Should().Contain("httponly").And.Contain("secure").And.Contain("samesite=lax");

            // le jeton doit porter isDemo, sinon la policy NotDemo ne protège plus rien
            var token = cookie.Split(';')[0]["SESSION_ID=".Length..];
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            jwt.Claims.Should().Contain(c => c.Type == "isDemo" && c.Value == "true");
            jwt.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == "Admin");
        }

        [Fact]
        public async Task DemoLogin_DemoStudent_Returns200_WithActivePhase()
        {
            _userInterfaceMock.Setup(x => x.GetUser("DEMO-STU-001")).Returns(DemoStudent("DEMO-STU-001"));
            _userProgramInterfaceMock.Setup(x => x.GetStudentPrograms("DEMO-STU-001"))
                .Returns(new List<ProgEnrFinDto> { new() { Title = "DEMO-INF", Status = ApplicationStatus.Enrolled } });

            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "student", account = 1 });
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            SessionCookie(response).Should().NotBeNull();
            body.ToLowerInvariant().Should().Contain("\"phase\":\"active\"");
        }

        [Fact]
        public async Task DemoLogin_AccountOmitted_DefaultsToFirstAccount()
        {
            _employeeInterfaceMock.Setup(x => x.GetEmployee("DEMO-PRO-001"))
                .Returns(DemoEmployee("DEMO-PRO-001", UserRole.Professor));
            GivenOpenContract("DEMO-PRO-001", UserRole.Professor);   // le seed donne un poste démo

            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "professor" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _employeeInterfaceMock.Verify(x => x.GetEmployee("DEMO-PRO-001"), Times.Once);
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task DemoLogin_ExistingNonDemoEmployee_Returns404_WithoutCookie()
        {
            _employeeInterfaceMock.Setup(x => x.GetEmployee("DEMO-ADM-001"))
                .Returns(DemoEmployee("DEMO-ADM-001", UserRole.Admin, isDemo: false));

            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "admin", account = 1 });

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            SessionCookie(response).Should().BeNull();
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task DemoLogin_ExistingNonDemoStudent_Returns404_WithoutCookie()
        {
            _userInterfaceMock.Setup(x => x.GetUser("DEMO-STU-001")).Returns(DemoStudent("DEMO-STU-001", isDemo: false));

            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "student", account = 1 });

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            SessionCookie(response).Should().BeNull();
        }

        [Fact]
        public async Task DemoLogin_AccountMissingInDatabase_Returns404()
        {
            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "director", account = 1 });

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            SessionCookie(response).Should().BeNull();
        }

        // ── helpers ───────────────────────────────────────────────────────────────

        private static string ResetToken(string code, UserRole role, string key = ResetKey)
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ResetKey"] = key, ["ResetIssuer"] = ResetIssuer })
                .Build();
            return new JwtService(config).GenerateResetToken(code, role);
        }

        private static string ExpiredResetToken(string code)
        {
            var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ResetKey)), SecurityAlgorithms.HmacSha256);
            var now = DateTime.UtcNow;
            var jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(ResetIssuer, ResetIssuer,
                new[] { new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub, code) },
                now.AddMinutes(-20), now.AddMinutes(-10), creds);
            return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(jwt);
        }

        private static Task<HttpResponseMessage> PutReset(HttpClient client, string url, string? cookie,
            string newPwd = ValidPassword, string userCode = "WHOEVER-1")
        {
            var req = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(new { userCode, newPwd }) };
            if (cookie != null) req.Headers.Add("Cookie", cookie);
            return client.SendAsync(req);
        }

        private static UserRole RoleFor(bool student) => student ? UserRole.Student : UserRole.Professor;

        private void VerifyNothingUpdated()
        {
            _employeeInterfaceMock.Verify(x => x.UpdatePasswordAsync(It.IsAny<ResetPasswordCredentials>()), Times.Never);
            _userInterfaceMock.Verify(x => x.UpdatePasswordAsync(It.IsAny<ResetPasswordCredentials>()), Times.Never);
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/Auth/reset/password", false)]
        [InlineData("/api/Auth/reset/password2", true)]
        public async Task ResetPassword_ValidToken_UpdatesTheTokenOwner_NotTheCodeInTheBody(string url, bool student)
        {
            var token = ResetToken("PRO-1", RoleFor(student));

            var response = await PutReset(CreateClient(), url, $"RESET_TOKEN={token}", userCode: "ADMIN-1");

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _updated!.UserCode.Should().Be("PRO-1");
            _updated.NewPwd.Should().Be("hashed");
            _authServiceMock.Verify(x => x.HashPassword("PRO-1", ValidPassword), Times.Once);
            if (student) _userInterfaceMock.Verify(x => x.UpdatePasswordAsync(It.IsAny<ResetPasswordCredentials>()), Times.Once);
            else _employeeInterfaceMock.Verify(x => x.UpdatePasswordAsync(It.IsAny<ResetPasswordCredentials>()), Times.Once);
        }

        // Régression : le cookie était posé sur /api/Auth/reset mais supprimé sur / (donc jamais supprimé)
        [Theory]
        [InlineData("/api/Auth/reset/password", false)]
        [InlineData("/api/Auth/reset/password2", true)]
        public async Task ResetPassword_Success_DeletesTheResetCookieOnItsOwnPath(string url, bool student)
        {
            var token = ResetToken("PRO-1", RoleFor(student));

            var response = await PutReset(CreateClient(), url, $"RESET_TOKEN={token}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.GetValues("Set-Cookie").Should().Contain(c =>
                c.StartsWith("RESET_TOKEN=;") && c.ToLowerInvariant().Contains("path=/api/auth/reset"));
        }

        [Theory]
        [InlineData("/api/Auth/reset/password")]
        [InlineData("/api/Auth/reset/password2")]
        public async Task ResetPassword_WeakPassword_Returns400_AndChangesNothing(string url)
        {
            var response = await PutReset(CreateClient(), url, cookie: null, newPwd: "Ab1!");

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            VerifyNothingUpdated();
        }

        [Fact]
        public async Task ResetPassword_EmptyPassword_Returns400()
        {
            var response = await PutReset(CreateClient(), "/api/Auth/reset/password", cookie: null, newPwd: "");

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            VerifyNothingUpdated();
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/Auth/reset/password")]
        [InlineData("/api/Auth/reset/password2")]
        public async Task ResetPassword_WithoutResetCookie_Returns401(string url)
        {
            var response = await PutReset(CreateClient(), url, cookie: null);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            VerifyNothingUpdated();
        }

        // Régression : un cookie de session ne remplace pas le jeton de réinitialisation
        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/Auth/reset/password")]
        [InlineData("/api/Auth/reset/password2")]
        public async Task ResetPassword_WithSessionCookieOnly_Returns401(string url)
        {
            var response = await PutReset(CreateClient(), url, "SESSION_ID=un-jeton-de-session");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            VerifyNothingUpdated();
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/Auth/reset/password", false)]
        [InlineData("/api/Auth/reset/password2", true)]
        public async Task ResetPassword_TokenSignedWithAnotherKey_Returns401(string url, bool student)
        {
            var forged = ResetToken("PRO-1", RoleFor(student), key: "UneAutreCleDeTestTotalementDifferente32c!!");

            var response = await PutReset(CreateClient(), url, $"RESET_TOKEN={forged}");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await MessageOf(response)).Should().Be(AuthController.ResetInvalidMessage);
            VerifyNothingUpdated();
        }

        [Theory]
        [InlineData("/api/Auth/reset/password")]
        [InlineData("/api/Auth/reset/password2")]
        public async Task ResetPassword_ExpiredToken_Returns401(string url)
        {
            var response = await PutReset(CreateClient(), url, $"RESET_TOKEN={ExpiredResetToken("PRO-1")}");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await MessageOf(response)).Should().Be(AuthController.ResetExpiredMessage);
            VerifyNothingUpdated();
        }

        // Régression : la vérification démo regardait la mauvaise table (étudiants pour les employés, et inversement)
        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/Auth/reset/password", false)]
        [InlineData("/api/Auth/reset/password2", true)]
        public async Task ResetPassword_DemoAccount_Returns403_AndChangesNothing(string url, bool student)
        {
            if (student)
                _userInterfaceMock.Setup(x => x.GetUser("DEMO-STU-001")).Returns(DemoStudent("DEMO-STU-001"));
            else
                _employeeInterfaceMock.Setup(x => x.GetEmployee("DEMO-ADM-001"))
                    .Returns(DemoEmployee("DEMO-ADM-001", UserRole.Admin));
            var token = ResetToken(student ? "DEMO-STU-001" : "DEMO-ADM-001", RoleFor(student));

            var response = await PutReset(CreateClient(), url, $"RESET_TOKEN={token}");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("DEMO_ACCOUNT");
            VerifyNothingUpdated();
        }

        [Theory]
        [InlineData("/api/Auth/prelogin", false)]
        [InlineData("/api/Auth/prelogin2", true)]
        public async Task Prelogin_ValidAccount_Returns200_AndIssuesAScopedResetCookie(string url, bool student)
        {
            GivenResetAccount(student, "PRO-1", isDemo: false);

            var response = await CreateClient().PostAsJsonAsync(url, new { code = "PRO-1", email = "x@example.com" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            var cookie = CookieOf(response, "RESET_TOKEN");
            cookie.Should().NotBeNull();
            cookie!.ToLowerInvariant().Should().Contain("httponly").And.Contain("secure")
                .And.Contain("samesite=lax").And.Contain("path=/api/auth/reset");

            // le jeton désigne bien le compte et son rôle
            var token = cookie.Split(';')[0]["RESET_TOKEN=".Length..];
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            jwt.Subject.Should().Be("PRO-1");
            jwt.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == (student ? "Student" : "Professor"));
        }

        [Theory]
        [InlineData("/api/Auth/prelogin")]
        [InlineData("/api/Auth/prelogin2")]
        public async Task Prelogin_UnknownAccount_Returns400_WithoutCookie(string url)
        {
            var response = await CreateClient().PostAsJsonAsync(url, new { code = "NOPE-1", email = "x@example.com" });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await response.Content.ReadAsStringAsync()).Should().Contain("Identifiants invalides.");
            CookieOf(response, "RESET_TOKEN").Should().BeNull();
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/Auth/prelogin", false)]
        [InlineData("/api/Auth/prelogin2", true)]
        public async Task Prelogin_DemoAccount_Returns403_WithDemoCode_AndNeverIssuesAResetCookie(string url, bool student)
        {
            GivenResetAccount(student, student ? "DEMO-STU-001" : "DEMO-ADM-001", isDemo: true);

            var response = await CreateClient().PostAsJsonAsync(url,
                new { code = student ? "DEMO-STU-001" : "DEMO-ADM-001", email = "x@example.com" });
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("DEMO_ACCOUNT");
            CookieOf(response, "RESET_TOKEN").Should().BeNull();
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/api/Auth/reset/password", true)]
        [InlineData("/api/Auth/reset/password2", false)]
        public async Task ResetPassword_TokenOfTheOtherKind_Returns401_AndChangesNothing(string url, bool tokenIsStudent)
        {
            var token = ResetToken("SOMEONE-1", tokenIsStudent ? UserRole.Student : UserRole.Professor);

            var response = await PutReset(CreateClient(), url, $"RESET_TOKEN={token}");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            VerifyNothingUpdated();
        }

        [Theory]
        [InlineData("/api/Auth/reset/password", false)]
        [InlineData("/api/Auth/reset/password2", true)]
        public async Task ResetPassword_WithoutUserCodeInTheBody_StillWorks(string url, bool student)
        {
            var token = ResetToken("PRO-1", RoleFor(student));
            var req = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(new { newPwd = ValidPassword }) };
            req.Headers.Add("Cookie", $"RESET_TOKEN={token}");

            var response = await CreateClient().SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _updated!.UserCode.Should().Be("PRO-1");
        }


        // ── Accès des employés : suspension et contrat (§2), rôle du contrat (§7) ──

        private void GivenOpenContract(string code, UserRole role) =>
            _employeeInterfaceMock.Setup(x => x.GetAssignments(code)).Returns(new List<EmployeesContracts>
            {
                new() { EmpCode = code, ContractCode = "C-" + code, RealStartingDate = new DateOnly(2020, 1, 5), RealSalary = "1",
                        AssignedByCode = "ADM-1", Contract = new Contracts { Code = "C-" + code, GrantedRole = role } }
            });

        private void GivenLogin(Employees employee) =>
            _authServiceMock.Setup(x => x.AuthenticateEmployee(It.IsAny<LoginCredentials>()))
                .Returns(new AuthResponse { Employee = employee, StatusCode = 200 });

        private Task<HttpResponseMessage> Login() =>
            CreateClient().PostAsJsonAsync("/api/Auth/login", new { code = "EMP-9", pwd = "Motdepasse123!" });

        [Fact]
        [Trait("Category", "Security")]
        public async Task Login_SuspendedEmployee_Returns403_WithoutCookie()
        {
            GivenLogin(new Employees { Code = "EMP-9", UserRole = UserRole.Professor, IsSuspended = true });
            GivenOpenContract("EMP-9", UserRole.Professor);

            var response = await Login();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("ACCOUNT_SUSPENDED");
            SessionCookie(response).Should().BeNull();
        }

        // Mauvais mot de passe : l'état du compte n'est jamais révélé
        [Fact]
        [Trait("Category", "Security")]
        public async Task Login_WrongPasswordOfASuspendedAccount_Returns400_NotSuspended()
        {
            _authServiceMock.Setup(x => x.AuthenticateEmployee(It.IsAny<LoginCredentials>()))
                .Returns(new AuthResponse { StatusCode = 400, ErrorMessage = "Identifiants invalides." });

            var response = await Login();

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await response.Content.ReadAsStringAsync()).Should().NotContain("ACCOUNT_SUSPENDED");
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task Login_NoActiveContract_Returns403()
        {
            GivenLogin(new Employees { Code = "EMP-9", UserRole = UserRole.Professor });

            var response = await Login();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("NO_ACTIVE_CONTRACT");
            SessionCookie(response).Should().BeNull();
        }

        // Le rôle du jeton vient du contrat en cours, pas de la copie en base
        [Fact]
        public async Task Login_RoleComesFromTheActiveContract()
        {
            GivenLogin(new Employees { Code = "EMP-9", UserRole = UserRole.Professor });
            GivenOpenContract("EMP-9", UserRole.Director);

            var response = await Login();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            var token = SessionCookie(response)!.Split(';')[0]["SESSION_ID=".Length..];
            new JwtSecurityTokenHandler().ReadJwtToken(token).Claims
                .Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == "Director");
            _employeeInterfaceMock.Verify(x => x.UpdateRole("EMP-9", UserRole.Director), Times.Once);
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task DemoLogin_DemoProfessorWithoutContract_Returns403()
        {
            _employeeInterfaceMock.Setup(x => x.GetEmployee("DEMO-PRO-001")).Returns(DemoEmployee("DEMO-PRO-001", UserRole.Professor));

            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "professor" });

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            SessionCookie(response).Should().BeNull();
        }

        // Une session ouverte ne survit pas à une suspension : 403 et cookie supprimé
        [Fact]
        [Trait("Category", "Security")]
        public async Task Reconnect_SuspendedEmployee_Returns403_AndDeletesTheSessionCookie()
        {
            _employeeInterfaceMock.Setup(x => x.GetEmployee("EMP-9"))
                .Returns(new Employees { Code = "EMP-9", UserRole = UserRole.Professor, IsSuspended = true });

            var response = await CreateClient().SendAsync(TestRequests.Create(HttpMethod.Get, "/api/Auth/reconnect", "Professor", false, "EMP-9"));

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("ACCOUNT_SUSPENDED");
            SessionCookie(response).Should().NotBeNull()
                .And.Subject.ToLowerInvariant().Should().Contain("expires=thu, 01 jan 1970");
        }


        // ── Format commun des réponses (voir claude/inventaire_erreurs_back.md) ──

        private static async Task<string?> MessageOf(HttpResponseMessage response) =>
            (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString();

        [Fact]
        public async Task Reconnect_AccountNoLongerExists_Returns401_WithAClearMessage()
        {
            var response = await CreateClient().SendAsync(TestRequests.Create(HttpMethod.Get, "/api/Auth/reconnect", "Professor", false, "GONE-1"));

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeFalse();
            body.GetProperty("message").GetString().Should().Be("Session expirée ou compte introuvable. Reconnectez-vous.");
        }

        [Fact]
        public async Task DemoLogin_WhenDisabled_SaysSo()
        {
            var response = await CreateClient(demoEnabled: false).PostAsJsonAsync(DemoLoginUrl, new { role = "admin" });

            (await MessageOf(response)).Should().Be("La connexion de démonstration n'est pas disponible.");
        }

        [Theory]
        [InlineData("/api/Auth/reset/password")]
        [InlineData("/api/Auth/reset/password2")]
        public async Task ResetPassword_WithoutResetCookie_TellsToStartAgain(string url)
        {
            var response = await PutReset(CreateClient(), url, cookie: null);

            (await MessageOf(response)).Should().Be(AuthController.ResetMissingMessage);
        }

        [Fact]
        public async Task Logout_ConfirmsInTheCommonFormat()
        {
            var response = await CreateClient().SendAsync(TestRequests.Create(HttpMethod.Post, "/api/Auth/logout", "Professor", false, "EMP-1"));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeTrue();
            body.GetProperty("message").GetString().Should().Be("Vous êtes déconnecté.");
        }

        // ── Cookie de session de login et login2 (verrouillé avant le partage de SetSessionCookie) ──

        private static void ShouldBeASecureSessionCookie(string? cookie, string expectedRole)
        {
            cookie.Should().NotBeNull();
            cookie!.ToLowerInvariant().Should().Contain("httponly").And.Contain("secure").And.Contain("samesite=lax").And.Contain("path=/");
            var token = cookie.Split(';')[0]["SESSION_ID=".Length..];
            new JwtSecurityTokenHandler().ReadJwtToken(token).Claims
                .Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == expectedRole);
        }

        [Fact]
        public async Task Login_Employee_SetsASecureSessionCookie()
        {
            GivenLogin(new Employees { Code = "EMP-9", UserRole = UserRole.Professor });
            GivenOpenContract("EMP-9", UserRole.Professor);

            var response = await Login();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            ShouldBeASecureSessionCookie(SessionCookie(response), "Professor");
        }

        [Fact]
        public async Task Login2_Student_SetsASecureSessionCookie_WithThePhase()
        {
            _authServiceMock.Setup(x => x.AuthenticateUser(It.IsAny<LoginCredentialsStudent>()))
                .Returns(new AuthResponse { User = DemoStudent("STU-9", isDemo: false), StatusCode = 200 });
            _userProgramInterfaceMock.Setup(x => x.GetStudentPrograms("STU-9"))
                .Returns(new List<ProgEnrFinDto> { new() { Title = "P", Status = ApplicationStatus.Enrolled } });

            var response = await CreateClient().PostAsJsonAsync("/api/Auth/login2", new { permanentCode = "STU-9", pwd = "Motdepasse123!" });
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            ShouldBeASecureSessionCookie(SessionCookie(response), "Student");
            body.ToLowerInvariant().Should().Contain("\"phase\":\"active\"");
        }

        [Fact]
        public async Task Login2_WrongPassword_Returns400_WithoutCookie()
        {
            _authServiceMock.Setup(x => x.AuthenticateUser(It.IsAny<LoginCredentialsStudent>()))
                .Returns(new AuthResponse { StatusCode = 400, ErrorMessage = "Identifiants invalides." });

            var response = await CreateClient().PostAsJsonAsync("/api/Auth/login2", new { permanentCode = "STU-9", pwd = "x" });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            SessionCookie(response).Should().BeNull();
        }

        // ── reset : seul le jeton peut donner « Token invalide » ──

        [Fact]
        public async Task ResetPassword_DatabaseFails_Returns500_NotInvalidToken()
        {
            _employeeInterfaceMock.Setup(x => x.UpdatePasswordAsync(It.IsAny<ResetPasswordCredentials>()))
                .ThrowsAsync(new InvalidOperationException("base indisponible"));

            var response = await PutReset(CreateClient(), "/api/Auth/reset/password", "RESET_TOKEN=" + ResetToken("EMP-1", UserRole.Professor));

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            (await MessageOf(response)).Should().NotBe(AuthController.ResetInvalidMessage);
        }

        [Fact]
        public async Task ResetPassword_MalformedToken_StillReturns401()
        {
            var response = await PutReset(CreateClient(), "/api/Auth/reset/password", "RESET_TOKEN=pas-un-jwt");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            VerifyNothingUpdated();
        }

        // ── Compte admin : jamais par « Mot de passe oublié » ─────────────────

        [Fact]
        [Trait("Category", "Security")]
        public async Task Prelogin_RealAdmin_Returns403_AndNeverIssuesAResetCookie()
        {
            _employeeInterfaceMock.Setup(x => x.GetEmployeeForReset(It.IsAny<ResetCredentialsDto>()))
                .Returns(DemoEmployee("emp1", UserRole.Admin, isDemo: false));

            var response = await CreateClient().PostAsJsonAsync("/api/Auth/prelogin", new { code = "emp1", email = "admin@example.com" });
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden, because: body);
            body.Should().Contain("FORBIDDEN_ROLE");
            CookieOf(response, "RESET_TOKEN").Should().BeNull();
        }

        // Jeton émis avant le correctif (ou fabriqué) : refusé quand même
        [Fact]
        [Trait("Category", "Security")]
        public async Task ResetPassword_AdminAccount_Returns403_AndChangesNothing()
        {
            _employeeInterfaceMock.Setup(x => x.GetEmployee("emp1")).Returns(DemoEmployee("emp1", UserRole.Admin, isDemo: false));
            var token = ResetToken("emp1", UserRole.Admin);

            var response = await PutReset(CreateClient(), "/api/Auth/reset/password", $"RESET_TOKEN={token}");

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("FORBIDDEN_ROLE");
            VerifyNothingUpdated();
        }


        // ── Compteur de la démo ────────────────────────────────────────────────

        [Fact]
        public async Task DemoLogin_Success_RecordsTheRole()
        {
            _employeeInterfaceMock.Setup(x => x.GetEmployee("DEMO-ADM-001")).Returns(DemoEmployee("DEMO-ADM-001", UserRole.Admin));

            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "Admin" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _demoStatsMock.Verify(x => x.RecordLogin(It.IsAny<DateOnly>(), "admin"), Times.Once);
        }

        // Le compteur ne doit jamais empêcher la connexion
        [Fact]
        public async Task DemoLogin_CounterFails_StillLogsIn()
        {
            _employeeInterfaceMock.Setup(x => x.GetEmployee("DEMO-ADM-001")).Returns(DemoEmployee("DEMO-ADM-001", UserRole.Admin));
            _demoStatsMock.Setup(x => x.RecordLogin(It.IsAny<DateOnly>(), It.IsAny<string>())).Throws(new InvalidOperationException("base indisponible"));

            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "admin" });

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            SessionCookie(response).Should().NotBeNull();
        }

        [Fact]
        public async Task DemoLogin_Refused_RecordsNothing()
        {
            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "inconnu" });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            _demoStatsMock.Verify(x => x.RecordLogin(It.IsAny<DateOnly>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task DemoStats_RealAdmin_ReturnsTotalsByRole()
        {
            _demoStatsMock.Setup(x => x.GetSince(It.IsAny<DateOnly>())).Returns(new List<DemoLoginDaily>
            {
                new() { Day = new DateOnly(2026, 12, 9), Role = "professor", Count = 3 },
                new() { Day = new DateOnly(2026, 12, 10), Role = "professor", Count = 2 },
                new() { Day = new DateOnly(2026, 12, 10), Role = "student", Count = 1 }
            });

            var response = await CreateClient().SendAsync(TestRequests.Create(HttpMethod.Get, "/api/Auth/demo-stats", "Admin", false, "emp1"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("\"total\":6").And.Contain("\"professor\":5").And.Contain("\"student\":1");
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("Admin", true, "DEMO_ACCOUNT")]
        [InlineData("Director", false, "FORBIDDEN_ROLE")]
        public async Task DemoStats_DemoAdminOrOtherRole_Returns403(string role, bool demo, string code)
        {
            var response = await CreateClient().SendAsync(TestRequests.Create(HttpMethod.Get, "/api/Auth/demo-stats", role, demo, "X-1"));

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain(code);
        }
    }
}
