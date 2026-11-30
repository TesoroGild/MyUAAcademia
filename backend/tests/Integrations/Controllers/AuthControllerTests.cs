using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using integrations.Helpers;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;

namespace integrations.Controllers
{
    public class AuthControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string DemoLoginUrl = "/api/Auth/demo-login";

        private readonly CustomWebApplicationFactory _factory;
        private readonly Mock<IEmployeeInterface> _employeeInterfaceMock = new();
        private readonly Mock<IUserInterface> _userInterfaceMock = new();
        private readonly Mock<IUserProgramInterface> _userProgramInterfaceMock = new();

        public AuthControllerTests(CustomWebApplicationFactory factory) => _factory = factory;

        private HttpClient CreateClient(bool demoEnabled = true) =>
            _factory.WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Demo:Enabled", demoEnabled ? "true" : "false");
                builder.UseSetting("Issuer", "MyUA-Test");
                builder.UseSetting("ExpiryHours", "2");
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IEmployeeInterface>(_ => _employeeInterfaceMock.Object);
                    services.AddScoped<IUserInterface>(_ => _userInterfaceMock.Object);
                    services.AddScoped<IUserProgramInterface>(_ => _userProgramInterfaceMock.Object);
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
            cookie!.ToLowerInvariant().Should().Contain("httponly").And.Contain("secure").And.Contain("samesite=none");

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

            var response = await CreateClient().PostAsJsonAsync(DemoLoginUrl, new { role = "professor" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _employeeInterfaceMock.Verify(x => x.GetEmployee("DEMO-PRO-001"), Times.Once);
        }

        // Sécurité : un code de démo qui existe mais n'est PAS un compte démo ne s'ouvre jamais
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
    }
}