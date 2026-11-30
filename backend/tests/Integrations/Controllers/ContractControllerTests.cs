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
                WorkShift = WorkShift.Day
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
        public async Task CreateContract_Returns500_WhenInterfaceReturnsNull()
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
                WorkShift = WorkShift.Day
            };

            _contractInterfaceMock
                .Setup(x => x.CreateContract(It.IsAny<Contracts>()))
                .Returns((Contracts)null);

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };
            var response = await _client.PostAsJsonAsync("/api/Contract", contractDto, jsonOptions);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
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
                WorkShift = WorkShift.Day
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
    }
}