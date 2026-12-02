using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Text;

namespace integrations.Controllers
{
    public class EmployeeControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string Url = "/api/Employee/users";
        private const string Body = "{\"code\":\"EMP-2\",\"firstName\":\"Marie\",\"lastName\":\"Dupont\",\"phoneNumber\":\"+15145550123\"}";

        private readonly HttpClient _client;
        private readonly Mock<IEmployeeInterface> _employees = new();
        private readonly Mock<IAuthService> _auth = new();

        public EmployeeControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IEmployeeInterface>(_ => _employees.Object);
                    services.AddScoped<IAuthService>(_ => _auth.Object);
                })).CreateClient();

            _employees.Setup(x => x.EmployeeExists("EMP-2")).Returns(true);
            _employees.Setup(x => x.UpdateEmployee(It.IsAny<EmployeeTU>())).Returns(new Employees
            {
                Code = "EMP-2",
                FirstName = "Marie",
                LastName = "Dupont",
                PhoneNumber = "+15145550123",
                Pwd = "HASH-SECRET",
                Nas = 123456789
            });
        }

        private Task<HttpResponseMessage> Put(string role, string body = Body, bool demo = false, string? code = null)
        {
            var req = TestRequests.Create(HttpMethod.Put, Url, role, demo, code);
            req.Content = new StringContent(body, Encoding.UTF8, "application/json");
            return _client.SendAsync(req);
        }

        // Faille fermée : avant, tout employé connecté pouvait modifier la fiche (et le mot de passe) d'un autre
        [Theory]
        [Trait("Category", "Security")]
        [InlineData("Professor")]
        [InlineData("Director")]
        [InlineData("Secretary")]
        [InlineData("Student")]
        public async Task UpdateEmployee_NonAdmin_Returns403(string role)
        {
            var response = await Put(role);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("FORBIDDEN_ROLE");
            _employees.Verify(x => x.UpdateEmployee(It.IsAny<EmployeeTU>()), Times.Never);
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task UpdateEmployee_ProfessorOnOwnCode_Returns403()
        {
            var response = await Put("Professor", code: "EMP-2");

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            _employees.Verify(x => x.UpdateEmployee(It.IsAny<EmployeeTU>()), Times.Never);
        }

        [Fact]
        public async Task UpdateEmployee_Admin_Returns200_WithoutHashNorNas()
        {
            var response = await Put("Admin");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("Dupont");
            body.Should().NotContain("HASH-SECRET").And.NotContain("\"pwd\"").And.NotContain("123456789");
        }

        // Le mot de passe ne passe plus par cette route : un pwd envoyé est ignoré
        [Fact]
        [Trait("Category", "Security")]
        public async Task UpdateEmployee_PwdInBody_IsIgnored()
        {
            var response = await Put("Admin", "{\"code\":\"EMP-2\",\"firstName\":\"Marie\",\"lastName\":\"Dupont\",\"pwd\":\"NouveauMdp123!\"}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            _auth.Verify(x => x.HashPassword(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task UpdateEmployee_DemoAdmin_Returns403_DemoAccount()
        {
            var response = await Put("Admin", demo: true);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("DEMO_ACCOUNT");
            _employees.Verify(x => x.UpdateEmployee(It.IsAny<EmployeeTU>()), Times.Never);
        }

        [Fact]
        public async Task UpdateEmployee_UnknownEmployee_Returns400()
        {
            var response = await Put("Admin", "{\"code\":\"NOPE\",\"firstName\":\"X\",\"lastName\":\"Y\"}");

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            _employees.Verify(x => x.UpdateEmployee(It.IsAny<EmployeeTU>()), Times.Never);
        }

        [Theory]
        [InlineData("514-555-0123")]
        [InlineData("5145550123")]
        public async Task CreateEmployee_PhoneNotE164_Returns400(string phone)
        {
            var body = "{\"birthDay\":\"1985-09-02\",\"createdByCode\":\"ADM-1\",\"email\":\"marie@example.com\",\"empStatus\":\"WorkPermit\","
                + "\"firstName\":\"Marie\",\"lastName\":\"Dupont\",\"nas\":123456789,\"phoneNumber\":\"" + phone + "\",\"sexe\":\"F\","
                + "\"streetAddress\":\"1234 rue des Erables\",\"nationality\":\"Francaise\",\"contractCode\":\"C-1\",\"jobTitle\":\"Professor\","
                + "\"realEndDate\":\"2027-12-31\",\"realSalary\":\"60000\",\"realStartingDate\":\"2027-01-05\"}";
            var req = TestRequests.Create(HttpMethod.Post, "/api/Employee/employee", "Admin");
            req.Content = new StringContent(body, Encoding.UTF8, "application/json");

            var response = await _client.SendAsync(req);
            var text = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: text);
            text.Should().Contain("\"PhoneNumber\"", because: "le refus doit venir du téléphone, pas d'un autre champ");
            _employees.Verify(x => x.CreateEmployee(It.IsAny<Employees>()), Times.Never);
        }
    }
}