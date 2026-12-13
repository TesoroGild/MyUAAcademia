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
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace integrations.Controllers
{
    public class ContractControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly Mock<IContractInterface> _contractInterfaceMock = new();

        public ContractControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IContractInterface>(_ => _contractInterfaceMock.Object);
                });
            }).CreateClient();
            _contractInterfaceMock.Setup(x => x.NextContractSequence(It.IsAny<string>())).Returns(100);
        }

        // ── POST /api/Contract ────────────────────────────────────────────────

        [Fact]
        public async Task CreateContract_Returns200_WhenContractIsValid()
        {
            // Arrange
            var contractDto = new ContractTCDto
            {
                Availability = "ASAP",
                BaseSalary = "90000",
                Department = "Informatique",
                Description = "Lorem ipsum dolor sit amet, consectetur adipiscing elit.",
                Faculty = "Sciences",
                JobTitle = "Chargé du programme",
                MaximumWage = 110000,
                MinimumWage = 80000,
                NumberOfHours = 24,
                StartingDate = new DateOnly(2026, 5, 5),
                TypeOfEmployment = EmploymentType.FullTime,
                TypeOfOffer = OfferType.Permanent,
                WorkShift = WorkShift.Day,
                GrantedRole = UserRole.Professor
            };

            _contractInterfaceMock
                .Setup(x => x.CreateContract(It.IsAny<Contracts>()))
                .Returns(new Contracts());

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };
            var response = await _client.PostAsJsonAsync("/api/Contract", contractDto, jsonOptions);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task CreateContract_Returns400_WhenContractIsNull()
        {
            // Arrange
            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var response = await _client.PostAsJsonAsync<ContractTCDto>("/api/Contract", null);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task CreateContract_DatabaseFails_Returns500_InTheCommonFormat()
        {
            // Arrange — le repository échoue
            var contractDto = new ContractTCDto
            {
                Availability = "Immédiate",
                BaseSalary = "65000",
                Department = "Informatique",
                Description = "Lorem ipsum dolor sit amet",
                Faculty = "Sciences",
                JobTitle = "Démonstrateur",
                MaximumWage = 90000,
                MinimumWage = 60000,
                NumberOfHours = 24,
                StartingDate = new DateOnly(2026, 6, 11),
                TypeOfEmployment = EmploymentType.FullTime,
                TypeOfOffer = OfferType.Permanent,
                WorkShift = WorkShift.Day,
                GrantedRole = UserRole.Professor
            };

            // Une vraie panne de base lève une exception : le gestionnaire global répond 500 au format commun
            _contractInterfaceMock
                .Setup(x => x.CreateContract(It.IsAny<Contracts>()))
                .Throws(new InvalidOperationException("base indisponible"));

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };
            var response = await _client.PostAsJsonAsync("/api/Contract", contractDto, jsonOptions);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeFalse();
            body.GetProperty("message").GetString().Should().NotContain("base indisponible");
        }

        //Il manque beaucoup de cas
        [Theory]
        [InlineData(EmploymentType.FullTime, "1")]
        [InlineData(EmploymentType.PartTime, "2")]
        public async Task CreateContract_GeneratesCorrectEmploymentCode(EmploymentType typeOfEmployment, string expectedCode)
        {
            // Arrange
            Contracts capturedContract = null;

            _contractInterfaceMock
                .Setup(x => x.CreateContract(It.IsAny<Contracts>()))
                .Callback<Contracts>(c => capturedContract = c)
                .Returns(new Contracts());

            var contractDto = new ContractTCDto
            {
                Availability = "ASAP",
                BaseSalary = "90000",
                Department = "Informatique",
                Description = "Lorem ipsum dolor sit amet",
                Faculty = "Sciences",
                JobTitle = "Chargé du programme",
                MaximumWage = 110000,
                MinimumWage = 80000,
                NumberOfHours = 24,
                StartingDate = new DateOnly(2026, 5, 5),
                TypeOfEmployment = typeOfEmployment,
                TypeOfOffer = OfferType.Permanent,
                WorkShift = WorkShift.Day,
                GrantedRole = UserRole.Professor
            };

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };
            await _client.PostAsJsonAsync("/api/Contract", contractDto, jsonOptions);

            // Assert — le code généré commence par le bon code emploi
            capturedContract.Code.Should().StartWith(expectedCode);
        }

        // ── GET /api/Contract ─────────────────────────────────────────────────

        [Fact]
        public async Task GetContracts_Returns200_WithListOfContracts()
        {
            // Arrange
            var contracts = new List<Contracts>
            {
                new Contracts { Code = "11091100" },
                new Contracts { Code = "12092100" },
            };

            _contractInterfaceMock
                .Setup(x => x.GetContracts())
                .Returns(contracts);

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };
            var response = await _client.GetAsync("/api/Contract");
            var result = await response.Content.ReadFromJsonAsync<List<Contracts>>(jsonOptions);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            result.Should().HaveCount(2);
        }

        [Fact]
        public async Task GetContracts_Returns200_WithEmptyList_WhenNoContractsExist()
        {
            // Arrange
            _contractInterfaceMock
                .Setup(x => x.GetContracts())
                .Returns(new List<Contracts>());

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };

            var response = await _client.GetAsync("/api/Contract");
            var result = await response.Content.ReadFromJsonAsync<List<Contracts>>(jsonOptions);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            result.Should().BeEmpty();
        }


        // ── Rôle donné par le poste (GrantedRole) ─────────────────────────────

        private static string BodyWithRole(string? grantedRole) =>
            "{\"availability\":\"Lundi au vendredi\",\"baseSalary\":\"60000\",\"department\":\"Informatique\",\"description\":\"Poste\","
            + "\"faculty\":\"Sciences\",\"jobTitle\":\"Professeure\",\"maximumWage\":80000,\"minimumWage\":50000,\"numberOfHours\":35,"
            + "\"startingDate\":\"2027-01-05\",\"typeOfEmployment\":\"FullTime\",\"typeOfOffer\":\"Permanent\",\"workShift\":\"Day\""
            + (grantedRole is null ? "" : ",\"grantedRole\":\"" + grantedRole + "\"") + "}";

        private Task<HttpResponseMessage> PostWithRole(string body, string role = "Admin")
        {
            var req = TestRequests.Create(HttpMethod.Post, "/api/Contract", role);
            req.Content = new StringContent(body, Encoding.UTF8, "application/json");
            return _client.SendAsync(req);
        }

        [Theory]
        [InlineData("Director", UserRole.Director)]
        [InlineData("Cashier", UserRole.Cashier)]
        public async Task CreateContract_GrantableRole_IsSaved(string sent, UserRole expected)
        {
            Contracts? captured = null;
            _contractInterfaceMock.Setup(x => x.CreateContract(It.IsAny<Contracts>()))
                .Callback<Contracts>(c => captured = c).Returns((Contracts c) => c);

            var response = await PostWithRole(BodyWithRole(sent));

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            captured!.GrantedRole.Should().Be(expected);
        }

        // Admin : compte institutionnel, sans contrat ; Student : pas un poste ; rôle absent : obligatoire
        [Theory]
        [InlineData("Admin")]
        [InlineData("Student")]
        [InlineData(null)]
        public async Task CreateContract_MissingOrNonGrantableRole_Returns400(string? sent)
        {
            var response = await PostWithRole(BodyWithRole(sent));

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            _contractInterfaceMock.Verify(x => x.CreateContract(It.IsAny<Contracts>()), Times.Never);
        }

        [Fact]
        [Trait("Category", "Security")]
        public async Task CreateContract_Professor_Returns403()
        {
            var response = await PostWithRole(BodyWithRole("Director"), role: "Professor");

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task CreateContract_UsesTheNextSequenceOfThePrefix()
        {
            Contracts? captured = null;
            _contractInterfaceMock.Setup(x => x.NextContractSequence("11094")).Returns(105);
            _contractInterfaceMock.Setup(x => x.CreateContract(It.IsAny<Contracts>()))
                .Callback<Contracts>(c => captured = c).Returns((Contracts c) => c);

            var response = await PostWithRole(BodyWithRole("Professor"));   // temps plein, permanent, Informatique, Sciences

            response.StatusCode.Should().Be(HttpStatusCode.OK, because: await response.Content.ReadAsStringAsync());
            captured!.Code.Should().Be("11094105");
        }

        [Fact]
        public async Task CreateContract_NoNumberLeft_Returns409()
        {
            _contractInterfaceMock.Setup(x => x.NextContractSequence(It.IsAny<string>())).Returns((int?)null);

            var response = await PostWithRole(BodyWithRole("Professor"));

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
            _contractInterfaceMock.Verify(x => x.CreateContract(It.IsAny<Contracts>()), Times.Never);
        }

        [Fact]
        public async Task CreateContract_ConcurrentDuplicate_Returns409()
        {
            _contractInterfaceMock.Setup(x => x.CreateContract(It.IsAny<Contracts>()))
                .Throws(new Microsoft.EntityFrameworkCore.DbUpdateException("duplicate key"));

            var response = await PostWithRole(BodyWithRole("Professor"));

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }
    }
}
