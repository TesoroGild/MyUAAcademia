using FluentAssertions;
using integrations.Helpers;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace integrations.Controllers
{
    public class EmployeeControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private const string Url = "/api/Employee/users";
        private const string Body = "{\"code\":\"EMP-2\",\"firstName\":\"Marie\",\"lastName\":\"Dupont\",\"phoneNumber\":\"+15145550123\"}";

        private readonly HttpClient _client;
        private readonly Mock<IEmployeeInterface> _employees = new();
        private readonly Mock<IDbContextTransaction> _transaction = new();
        private readonly Mock<IAuthService> _auth = new();
        private readonly Mock<IUserInterface> _users = new();
        private readonly Mock<IContractInterface> _contracts = new();
        private EmployeeTU? _update;

        public EmployeeControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IEmployeeInterface>(_ => _employees.Object);
                    services.AddScoped<IAuthService>(_ => _auth.Object);
                    services.AddScoped<IUserInterface>(_ => _users.Object);
                    services.AddScoped<IContractInterface>(_ => _contracts.Object);
                })).CreateClient();

            _employees.Setup(x => x.EmployeeExists("EMP-2")).Returns(true);
            _employees.Setup(x => x.BeginTransactionAsync()).ReturnsAsync(_transaction.Object);
            _contracts.Setup(x => x.GetContract("C-1")).Returns(new Contracts { Code = "C-1", GrantedRole = MyUAAcademiaB.Enums.UserRole.Professor });
            _employees.Setup(x => x.GetEmployee("EMP-2")).Returns(new Employees
            {
                Code = "EMP-2",
                FirstName = "Marie",
                LastName = "Dupont",
                BirthDay = new DateOnly(1985, 9, 2),
                ProfessionalEmail = "marie.dupont@myua.ca",
                Nationality = "Francaise",
                PersonalEmail = "marie@example.com",
                StreetAddress = "1 rue A",
                Nas = 123456789
            });
            _employees.Setup(x => x.UpdateEmployee(It.IsAny<EmployeeTU>()))
                .Callback<EmployeeTU>(e => _update = e)
                .Returns(new Employees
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
        public async Task UpdateEmployee_UnknownEmployee_Returns404()
        {
            var response = await Put("Admin", "{\"code\":\"NOPE\",\"firstName\":\"X\",\"lastName\":\"Y\"}");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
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


        // ── Identité (spec « modification des profils », §2) ───────────────────

        // Correction du nom : le courriel professionnel suit le nom, le code employé ne change pas
        [Fact]
        public async Task UpdateEmployee_AdminCorrectsLastName_RegeneratesProfessionalEmail()
        {
            var response = await Put("Admin", "{\"code\":\"EMP-2\",\"lastName\":\"Durand\"}");

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _update!.Code.Should().Be("EMP-2");
            _update.NewProfessionalEmail.Should().Be("marie.durand@myua.ca");
        }

        [Fact]
        public async Task UpdateEmployee_SameName_KeepsProfessionalEmail()
        {
            var response = await Put("Admin");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            _update!.NewProfessionalEmail.Should().BeNull();
        }

        [Fact]
        public async Task UpdateEmployee_IdentityAndContact_ArePassedToTheRepository()
        {
            var response = await Put("Admin", "{\"code\":\"EMP-2\",\"birthDay\":\"1985-09-03\",\"sexe\":\"F\",\"nationality\":\"Canadienne\","
                + "\"legalStatus\":\"Citizen\",\"streetAddress\":\"2 rue B\",\"personalEmail\":\"marie@example.com\",\"nas\":123456789}");

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _update!.BirthDay.Should().Be(new DateOnly(1985, 9, 3));
            _update.LegalStatus.Should().Be(MyUAAcademiaB.Enums.LegalStatus.Citizen);
            _update.Nas.Should().Be(123456789);
            _update.PersonalEmail.Should().Be("marie@example.com");
        }

        [Theory]
        [InlineData("{\"code\":\"EMP-2\",\"birthDay\":\"2010-01-01\"}")]     // moins de 18 ans
        [InlineData("{\"code\":\"EMP-2\",\"sexe\":\"X\"}")]
        [InlineData("{\"code\":\"EMP-2\",\"nas\":12345}")]
        [InlineData("{\"code\":\"EMP-2\",\"personalEmail\":\"pas-un-courriel\"}")]
        public async Task UpdateEmployee_InvalidValue_Returns400(string json)
        {
            var response = await Put("Admin", json);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: await response.Content.ReadAsStringAsync());
            _employees.Verify(x => x.UpdateEmployee(It.IsAny<EmployeeTU>()), Times.Never);
        }

        // Création : date invalide (avant, enregistrée comme le 1er janvier de l'an 1) et bornes d'âge
        [Theory]
        [InlineData("02/09/1985")]
        [InlineData("2010-01-01")]
        public async Task CreateEmployee_InvalidOrTooYoungBirthDay_Returns400(string birthDay)
        {
            var body = "{\"birthDay\":\"" + birthDay + "\",\"createdByCode\":\"ADM-1\",\"email\":\"marie@example.com\",\"empStatus\":\"WorkPermit\","
                + "\"firstName\":\"Marie\",\"lastName\":\"Dupont\",\"nas\":123456789,\"phoneNumber\":\"+15145550123\",\"sexe\":\"F\","
                + "\"streetAddress\":\"1234 rue des Erables\",\"nationality\":\"Francaise\",\"contractCode\":\"C-1\",\"jobTitle\":\"Professeur\","
                + "\"realEndDate\":\"2027-12-31\",\"realSalary\":\"60000\",\"realStartingDate\":\"2027-01-05\"}";
            var req = TestRequests.Create(HttpMethod.Post, "/api/Employee/employee", "Admin");
            req.Content = new StringContent(body, Encoding.UTF8, "application/json");

            var response = await _client.SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, because: await response.Content.ReadAsStringAsync());
            _employees.Verify(x => x.CreateEmployee(It.IsAny<Employees>()), Times.Never);
        }

        private Task<HttpResponseMessage> Get(string url, string role, string? code = null) =>
            _client.SendAsync(TestRequests.Create(HttpMethod.Get, url, role, false, code));

        [Fact]
        public async Task GetEmployee_Admin_SeesPersonalData_IsoBirthDay_NoNas()
        {
            var body = await (await Get("/api/Employee/employee/EMP-2", "Admin", "ADM-1")).Content.ReadAsStringAsync();

            body.Should().Contain("marie@example.com").And.Contain("1 rue A").And.Contain("Francaise").And.Contain("1985-09-02");
            body.Should().NotContain("123456789");
        }

        [Fact]
        public async Task GetEmployee_Self_SeesPersonalData()
        {
            var body = await (await Get("/api/Employee/employee/EMP-2", "Professor", "EMP-2")).Content.ReadAsStringAsync();

            body.Should().Contain("marie@example.com").And.Contain("1 rue A");
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("Professor")]
        [InlineData("Director")]
        public async Task GetEmployee_OtherEmployee_DoesNotSeePersonalData(string role)
        {
            var response = await Get("/api/Employee/employee/EMP-2", role, "EMP-9");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            body.Should().Contain("Dupont");
            body.Should().NotContain("marie@example.com").And.NotContain("1 rue A").And.NotContain("123456789");
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("Admin", true)]
        [InlineData("Director", false)]
        public async Task GetEmployees_PersonalDataOnlyForAdmin(string role, bool visible)
        {
            _employees.Setup(x => x.GetEmployees()).Returns(new List<Employees>
            {
                new() { Code = "EMP-2", FirstName = "Marie", LastName = "Dupont", PersonalEmail = "marie@example.com", StreetAddress = "1 rue A" }
            });

            var body = await (await Get("/api/Employee/employees", role, "X-1")).Content.ReadAsStringAsync();

            body.Contains("marie@example.com").Should().Be(visible);
            body.Should().Contain("Dupont");
        }


        // ── Création : dates d'audit et appelant ──────────────────────────────

        [Fact]
        public async Task CreateEmployee_RecordsCallerAndDates_HashesWithTheRealCode()
        {
            Employees? created = null;
            EmployeesContracts? assignment = null;
            _employees.Setup(x => x.CreateEmployee(It.IsAny<Employees>()))
                .Callback<Employees>(e => created = e).Returns((Employees e) => e);
            _employees.Setup(x => x.CreateUserContract(It.IsAny<EmployeesContracts>()))
                .Callback<EmployeesContracts>(c => assignment = c).Returns((EmployeesContracts c) => c);

            var body = "{\"birthDay\":\"1985-09-02\",\"createdByCode\":\"SOMEONE-ELSE\",\"email\":\"marie@example.com\",\"empStatus\":\"WorkPermit\","
                + "\"firstName\":\"Marie\",\"lastName\":\"Dupont\",\"nas\":123456789,\"phoneNumber\":\"+15145550123\",\"sexe\":\"F\","
                + "\"streetAddress\":\"1234 rue des Erables\",\"nationality\":\"Francaise\",\"contractCode\":\"C-1\",\"jobTitle\":\"Professeur\","
                + "\"realEndDate\":\"2027-12-31\",\"realSalary\":\"60000\",\"realStartingDate\":\"2027-01-05\"}";
            var req = TestRequests.Create(HttpMethod.Post, "/api/Employee/employee", "Admin", false, "ADM-1");
            req.Content = new StringContent(body, Encoding.UTF8, "application/json");

            var response = await _client.SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            created!.CreatedByCode.Should().Be("ADM-1");
            created.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
            created.IsSuspended.Should().BeFalse();
            assignment!.AssignedByCode.Should().Be("ADM-1");
            assignment.AssignedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
            _auth.Verify(x => x.HashPassword(created.Code!, It.IsAny<string>()), Times.Once);   // avant : haché avec un code vide
        }


        // ── Rôle donné par le poste ─────────────────────────────────────────

        private static string CreationBody(string contractCode, string jobTitle) =>
            "{\"birthDay\":\"1985-09-02\",\"createdByCode\":\"ADM-1\",\"email\":\"marie@example.com\",\"empStatus\":\"WorkPermit\","
            + "\"firstName\":\"Marie\",\"lastName\":\"Dupont\",\"nas\":123456789,\"phoneNumber\":\"+15145550123\",\"sexe\":\"F\","
            + "\"streetAddress\":\"1234 rue des Erables\",\"nationality\":\"Francaise\",\"contractCode\":\"" + contractCode + "\",\"jobTitle\":\"" + jobTitle + "\","
            + "\"realEndDate\":\"2027-12-31\",\"realSalary\":\"60000\",\"realStartingDate\":\"2027-01-05\"}";

        private Task<HttpResponseMessage> PostEmployee(string body)
        {
            var req = TestRequests.Create(HttpMethod.Post, "/api/Employee/employee", "Admin", false, "ADM-1");
            req.Content = new StringContent(body, Encoding.UTF8, "application/json");
            return _client.SendAsync(req);
        }

        // Régression : « Professeure » ne correspondait à rien et la création finissait en 500
        [Fact]
        public async Task CreateEmployee_RoleComesFromTheContract_NotTheJobTitle()
        {
            Employees? created = null;
            _contracts.Setup(x => x.GetContract("C-DIR")).Returns(new Contracts { Code = "C-DIR", GrantedRole = MyUAAcademiaB.Enums.UserRole.Director });
            _employees.Setup(x => x.CreateEmployee(It.IsAny<Employees>())).Callback<Employees>(e => created = e).Returns((Employees e) => e);
            _employees.Setup(x => x.CreateUserContract(It.IsAny<EmployeesContracts>())).Returns((EmployeesContracts c) => c);

            var response = await PostEmployee(CreationBody("C-DIR", "Professeure"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            created!.UserRole.Should().Be(MyUAAcademiaB.Enums.UserRole.Director);
        }

        // La preuve sur une vraie base est dans databases.EmployeeCreationTests ; ici : la transaction n'est pas validée
        [Fact]
        public async Task CreateEmployee_InitialContractNotSaved_Returns500_WithoutCommitting()
        {
            _contracts.Setup(x => x.GetContract("C-DIR")).Returns(new Contracts { Code = "C-DIR", GrantedRole = MyUAAcademiaB.Enums.UserRole.Director });
            _employees.Setup(x => x.CreateEmployee(It.IsAny<Employees>())).Returns((Employees e) => e);
            _employees.Setup(x => x.CreateUserContract(It.IsAny<EmployeesContracts>())).Throws(new InvalidOperationException("panne simulée"));

            var response = await PostEmployee(CreationBody("C-DIR", "Directrice"));

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            _transaction.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateEmployee_Success_CommitsOnce()
        {
            _contracts.Setup(x => x.GetContract("C-DIR")).Returns(new Contracts { Code = "C-DIR", GrantedRole = MyUAAcademiaB.Enums.UserRole.Director });
            _employees.Setup(x => x.CreateEmployee(It.IsAny<Employees>())).Returns((Employees e) => e);
            _employees.Setup(x => x.CreateUserContract(It.IsAny<EmployeesContracts>())).Returns((EmployeesContracts c) => c);

            var response = await PostEmployee(CreationBody("C-DIR", "Directrice"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _transaction.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateEmployee_UnknownContract_Returns404_NothingCreated()
        {
            var response = await PostEmployee(CreationBody("NOPE", "Professeur"));

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            _employees.Verify(x => x.CreateEmployee(It.IsAny<Employees>()), Times.Never);
        }


        // ── Attributions de postes (§8) ─────────────────────────────────────

        private Task<HttpResponseMessage> Send(HttpMethod method, string url, string role, string? body = null)
        {
            var req = TestRequests.Create(method, url, role, false, "ADM-1");
            if (body != null) req.Content = new StringContent(body, Encoding.UTF8, "application/json");
            return _client.SendAsync(req);
        }

        [Fact]
        public async Task AssignContract_Returns201_WithStatusAndCaller()
        {
            _employees.Setup(x => x.CreateUserContract(It.IsAny<EmployeesContracts>())).Returns((EmployeesContracts c) => c);

            var response = await Send(HttpMethod.Post, "/api/Employee/EMP-2/contracts", "Secretary",
                "{\"contractCode\":\"C-1\",\"realStartingDate\":\"2099-01-05\",\"realSalary\":\"78000\"}");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.Created, because: body);
            body.Should().Contain("\"status\":\"Upcoming\"").And.Contain("\"assignedByCode\":\"ADM-1\"").And.Contain("\"grantedRole\":\"Professor\"");
        }

        [Fact]
        public async Task AssignContract_Overlap_Returns409WithCode()
        {
            _employees.Setup(x => x.GetAssignments("EMP-2")).Returns(new List<EmployeesContracts>
            {
                new() { EmpCode = "EMP-2", ContractCode = "C-OLD", RealStartingDate = new DateOnly(2026, 1, 5), RealSalary = "1", AssignedByCode = "ADM-1" }
            });

            var response = await Send(HttpMethod.Post, "/api/Employee/EMP-2/contracts", "Admin",
                "{\"contractCode\":\"C-1\",\"realStartingDate\":\"2027-01-05\",\"realSalary\":\"78000\"}");

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await response.Content.ReadAsStringAsync()).Should().Contain("CONTRACT_OVERLAP");
            _employees.Verify(x => x.CreateUserContract(It.IsAny<EmployeesContracts>()), Times.Never);
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("Professor")]
        [InlineData("Student")]
        public async Task AssignContract_NonStaff_Returns403(string role)
        {
            var response = await Send(HttpMethod.Post, "/api/Employee/EMP-2/contracts", role,
                "{\"contractCode\":\"C-1\",\"realStartingDate\":\"2027-01-05\",\"realSalary\":\"78000\"}");

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task EndContract_Returns200_WithTheNewEndDate()
        {
            _employees.Setup(x => x.GetAssignment("EMP-2", "C-1")).Returns(new EmployeesContracts
            {
                EmpCode = "EMP-2",
                ContractCode = "C-1",
                RealStartingDate = new DateOnly(2026, 1, 5),
                RealSalary = "1",
                AssignedByCode = "ADM-1",
                Contract = new Contracts { Code = "C-1", GrantedRole = MyUAAcademiaB.Enums.UserRole.Professor }
            });

            var response = await Send(HttpMethod.Put, "/api/Employee/EMP-2/contracts/C-1/end", "Director", "{\"realEndDate\":\"2026-03-31\"}");

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            (await response.Content.ReadAsStringAsync()).Should().Contain("2026-03-31");
        }

        [Fact]
        public async Task GetAssignments_ListsAllWithStatus()
        {
            _employees.Setup(x => x.GetAssignments(null)).Returns(new List<EmployeesContracts>
            {
                new() { EmpCode = "EMP-2", ContractCode = "C-1", RealStartingDate = new DateOnly(2020, 1, 5), RealSalary = "1", AssignedByCode = "ADM-1",
                        Employee = new Employees { Code = "EMP-2", LastName = "Dupont" } }
            });

            var response = await Send(HttpMethod.Get, "/api/Employee/contracts", "Admin");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().Contain("Dupont").And.Contain("\"status\":\"Active\"");
        }

        // ── Suspension (§3) ─────────────────────────────────────────────────

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Suspend_Admin_SetsTheFlag_Returns200(bool suspended)
        {
            var response = await Send(HttpMethod.Put, "/api/Employee/suspend", "Admin",
                "{\"code\":\"EMP-2\",\"isSuspended\":" + suspended.ToString().ToLower() + "}");

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            _employees.Verify(x => x.SetSuspended("EMP-2", suspended), Times.Once);
        }

        // Le compte institutionnel ne peut pas se verrouiller lui-même
        [Fact]
        [Trait("Category", "Security")]
        public async Task Suspend_TargetAdmin_Returns403()
        {
            _employees.Setup(x => x.GetEmployee("ADM-9")).Returns(new Employees { Code = "ADM-9", UserRole = MyUAAcademiaB.Enums.UserRole.Admin });

            var response = await Send(HttpMethod.Put, "/api/Employee/suspend", "Admin", "{\"code\":\"ADM-9\",\"isSuspended\":true}");

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("FORBIDDEN_ROLE");
            _employees.Verify(x => x.SetSuspended(It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
        }

        [Fact]
        public async Task Suspend_UnknownEmployee_Returns404()
        {
            var response = await Send(HttpMethod.Put, "/api/Employee/suspend", "Admin", "{\"code\":\"NOPE\",\"isSuspended\":true}");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("Director")]
        [InlineData("Secretary")]
        [InlineData("Professor")]
        public async Task Suspend_NonAdmin_Returns403(string role)
        {
            var response = await Send(HttpMethod.Put, "/api/Employee/suspend", role, "{\"code\":\"EMP-2\",\"isSuspended\":true}");

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            _employees.Verify(x => x.SetSuspended(It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task Suspend_DemoAdmin_Returns403_DemoAccount()
        {
            var req = TestRequests.Create(HttpMethod.Put, "/api/Employee/suspend", "Admin", true, "DEMO-ADM-001");
            req.Content = new StringContent("{\"code\":\"EMP-2\",\"isSuspended\":true}", Encoding.UTF8, "application/json");

            var response = await _client.SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("DEMO_ACCOUNT");
        }


        // ── État dans EmployeeTDDto (§4) ──────────────────────────────────────

        private static readonly DateOnly TenDaysAgo = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);

        private static EmployeesContracts Assignment(string emp, DateOnly start, DateOnly? end) => new()
        {
            EmpCode = emp,
            ContractCode = "C-" + emp,
            RealStartingDate = start,
            RealEndDate = end,
            RealSalary = "1",
            AssignedByCode = "ADM-1"
        };

        // Contrat fini il y a 10 jours : hors poste, mais encore l'accès (grâce)
        [Fact]
        public async Task GetEmployee_InGrace_IsOffDutyButHasAccess()
        {
            _employees.Setup(x => x.GetAssignments("EMP-2")).Returns([Assignment("EMP-2", new DateOnly(2020, 1, 5), TenDaysAgo)]);

            var body = await (await Get("/api/Employee/employee/EMP-2", "Admin", "ADM-1")).Content.ReadAsStringAsync();

            body.Should().Contain("\"isSuspended\":false").And.Contain("\"isOnDuty\":false").And.Contain("\"hasAccess\":true");
        }

        [Fact]
        public async Task GetEmployee_Suspended_HasNoAccess()
        {
            _employees.Setup(x => x.GetEmployee("EMP-2")).Returns(new Employees { Code = "EMP-2", LastName = "Dupont", IsSuspended = true });
            _employees.Setup(x => x.GetAssignments("EMP-2")).Returns([Assignment("EMP-2", new DateOnly(2020, 1, 5), null)]);

            var body = await (await Get("/api/Employee/employee/EMP-2", "Admin", "ADM-1")).Content.ReadAsStringAsync();

            body.Should().Contain("\"isSuspended\":true").And.Contain("\"isOnDuty\":true").And.Contain("\"hasAccess\":false");
        }

        [Fact]
        public async Task GetEmployee_Admin_IsOnDutyWithoutContract()
        {
            _employees.Setup(x => x.EmployeeExists("ADM-9")).Returns(true);
            _employees.Setup(x => x.GetEmployee("ADM-9")).Returns(new Employees { Code = "ADM-9", UserRole = MyUAAcademiaB.Enums.UserRole.Admin });

            var body = await (await Get("/api/Employee/employee/ADM-9", "Admin", "ADM-1")).Content.ReadAsStringAsync();

            body.Should().Contain("\"isOnDuty\":true").And.Contain("\"hasAccess\":true");
        }

        // Liste : une seule lecture des attributions pour tous les employés
        [Fact]
        public async Task GetEmployees_ComputesEachStatus_WithASingleAssignmentQuery()
        {
            _employees.Setup(x => x.GetEmployees()).Returns(new List<Employees>
            {
                new() { Code = "EMP-2", LastName = "Dupont" },
                new() { Code = "EMP-3", LastName = "Martin" }
            });
            _employees.Setup(x => x.GetAssignments(null)).Returns([Assignment("EMP-2", new DateOnly(2020, 1, 5), null)]);

            var response = await Get("/api/Employee/employees", "Admin", "ADM-1");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            body.Should().MatchRegex("\"code\":\"EMP-2\".*\"isOnDuty\":true");
            body.Should().MatchRegex("\"code\":\"EMP-3\".*\"hasAccess\":false");
            _employees.Verify(x => x.GetAssignments(null), Times.Once);
            _employees.Verify(x => x.GetAssignments(It.Is<string>(c => c != null)), Times.Never);
        }

        // ── Poste affiché dans la liste et la fiche ─────────────────────────────

        private static EmployeesContracts Assignment(string emp, DateOnly start, DateOnly? end, string job, string department,
            OfferType offer = OfferType.Permanent, EmploymentType employment = EmploymentType.FullTime)
        {
            var assignment = Assignment(emp, start, end);
            assignment.ContractCode = $"C-{job}";
            assignment.Contract = new Contracts
            {
                Code = assignment.ContractCode,
                JobTitle = job,
                Department = department,
                Faculty = "Sciences",
                TypeOfOffer = offer,
                TypeOfEmployment = employment
            };
            return assignment;
        }

        private async Task<JsonElement> GetJson(string url)
        {
            var response = await Get(url, "Admin", "ADM-1");
            var body = await response.Content.ReadAsStringAsync();
            response.StatusCode.Should().Be(HttpStatusCode.OK, because: body);
            return JsonDocument.Parse(body).RootElement;
        }

        [Fact]
        public async Task GetEmployee_ShowsTheCurrentPosition_NotAnOlderOne()
        {
            _employees.Setup(x => x.GetAssignments("EMP-2")).Returns(
            [
                Assignment("EMP-2", new DateOnly(2018, 1, 8), new DateOnly(2019, 12, 20), "Chargée de cours", "Mathématiques",
                    OfferType.FixedTerm, EmploymentType.PartTime),
                Assignment("EMP-2", new DateOnly(2020, 1, 6), null, "Professeure", "Informatique")
            ]);

            var employee = await GetJson("/api/Employee/employee/EMP-2");

            employee.GetProperty("job").GetString().Should().Be("Professeure");
            employee.GetProperty("department").GetString().Should().Be("Informatique");
            employee.GetProperty("faculty").GetString().Should().Be("Sciences");
            employee.GetProperty("dateOfTakingOffice").GetString().Should().Be("2020-01-06");
            employee.GetProperty("contracts").GetString().Should().Be("C-Professeure");
            employee.GetProperty("typeOfOffer").GetString().Should().Be("Permanent");
            employee.GetProperty("typeOfEmployment").GetString().Should().Be("FullTime");
        }

        // Plus aucun poste en cours : la fiche montre le dernier occupé
        [Fact]
        public async Task GetEmployee_WithEveryPositionEnded_ShowsTheLatest()
        {
            _employees.Setup(x => x.GetAssignments("EMP-2")).Returns(
            [
                Assignment("EMP-2", new DateOnly(2015, 1, 5), new DateOnly(2016, 6, 30), "Technicienne", "Informatique"),
                Assignment("EMP-2", new DateOnly(2018, 1, 8), new DateOnly(2019, 12, 20), "Chargée de cours", "Mathématiques",
                    OfferType.FixedTerm, EmploymentType.PartTime)
            ]);

            var employee = await GetJson("/api/Employee/employee/EMP-2");

            employee.GetProperty("job").GetString().Should().Be("Chargée de cours");
            employee.GetProperty("typeOfOffer").GetString().Should().Be("FixedTerm");
            employee.GetProperty("typeOfEmployment").GetString().Should().Be("PartTime");
        }

        // Sans attribution (l'admin) : poste vide, sans erreur ; le drapeau démo est exposé
        [Fact]
        public async Task GetEmployees_FillsEachPosition_AndTheDemoFlag()
        {
            _employees.Setup(x => x.GetEmployees()).Returns(new List<Employees>
            {
                new() { Code = "EMP-2", LastName = "Dupont", IsDemo = true },
                new() { Code = "ADM-9", LastName = "Admin", UserRole = UserRole.Admin }
            });
            _employees.Setup(x => x.GetAssignments(null)).Returns([Assignment("EMP-2", new DateOnly(2020, 1, 6), null, "Professeure", "Informatique")]);

            var employees = (await GetJson("/api/Employee/employees")).EnumerateArray().ToList();

            var professor = employees.Single(e => e.GetProperty("code").GetString() == "EMP-2");
            professor.GetProperty("job").GetString().Should().Be("Professeure");
            professor.GetProperty("isDemo").GetBoolean().Should().BeTrue();

            var admin = employees.Single(e => e.GetProperty("code").GetString() == "ADM-9");
            admin.GetProperty("job").ValueKind.Should().Be(JsonValueKind.Null);
            admin.GetProperty("dateOfTakingOffice").ValueKind.Should().Be(JsonValueKind.Null);
            admin.GetProperty("isDemo").GetBoolean().Should().BeFalse();
        }

        private static string CreationBodyWithEnd(string realEndDateJson) =>
            "{\"birthDay\":\"1985-09-02\",\"email\":\"marie@example.com\",\"empStatus\":\"WorkPermit\","
            + "\"firstName\":\"Marie\",\"lastName\":\"Dupont\",\"nas\":123456789,\"phoneNumber\":\"+15145550123\",\"sexe\":\"F\","
            + "\"streetAddress\":\"1234 rue des Erables\",\"nationality\":\"Francaise\",\"contractCode\":\"C-1\",\"jobTitle\":\"Professeur\","
            + "\"realSalary\":\"60000\",\"realStartingDate\":\"2027-01-05\"" + realEndDateJson + "}";

        // Régression : null était refusé, et une date absente devenait 0001-01-01 (400)
        [Theory]
        [InlineData(",\"realEndDate\":null")]
        [InlineData("")]
        public async Task CreateEmployee_OpenEndedInitialContract_IsAccepted(string realEndDateJson)
        {
            EmployeesContracts? assignment = null;
            _employees.Setup(x => x.CreateEmployee(It.IsAny<Employees>())).Returns((Employees e) => e);
            _employees.Setup(x => x.CreateUserContract(It.IsAny<EmployeesContracts>()))
                .Callback<EmployeesContracts>(c => assignment = c).Returns((EmployeesContracts c) => c);

            var response = await PostEmployee(CreationBodyWithEnd(realEndDateJson));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            assignment!.RealEndDate.Should().BeNull();
        }

        // « existe déjà » : 409 (conflit avec l'existant), et non plus 422
        [Fact]
        public async Task CreateEmployee_CodeAlreadyTaken_Returns409_NothingCreated()
        {
            _employees.Setup(x => x.EmployeeExists(It.IsAny<string>())).Returns(true);

            var response = await PostEmployee(CreationBodyWithEnd(""));

            response.StatusCode.Should().Be(HttpStatusCode.Conflict, because: await response.Content.ReadAsStringAsync());
            var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeFalse();
            body.GetProperty("message").GetString().Should().Be("L'employé existe déjà.");
            _employees.Verify(x => x.CreateEmployee(It.IsAny<Employees>()), Times.Never);
        }

        [Fact]
        public async Task CreateEmployee_EndBeforeStart_Returns400_NothingCreated()
        {
            var response = await PostEmployee(CreationBodyWithEnd(",\"realEndDate\":\"2027-01-04\""));

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            _employees.Verify(x => x.CreateEmployee(It.IsAny<Employees>()), Times.Never);
        }
    }
}
