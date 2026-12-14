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
    public class ProgramControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly Mock<IProgramInterface> _programInterfaceMock = new();
        private readonly Mock<IUserInterface> _userInterfaceMock = new();
        private readonly Mock<IUserProgramInterface> _userProgramInterfaceMock = new();

        public ProgramControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.AddScoped<IProgramInterface>(_ => _programInterfaceMock.Object);
                    services.AddScoped<IUserProgramInterface>(_ => _userProgramInterfaceMock.Object);
                    services.AddScoped<IUserInterface>(_ => _userInterfaceMock.Object);
                });
            }).CreateClient();
        }

        // ── POST /api/Program/program ─────────────────────────────────────────

        [Fact]
        public async Task CreateProgram_Returns200_WhenProgramIsValid()
        {
            // Arrange
            var programDto = new ProgramDto
            {
                Title = "Nouveau Programme",
                ProgramName = "NP",
                Descriptions = "Lorem ipsum dolor sit amet,",
                Grade = Grade.Doctorate,
                Department = "Art",
                Faculty = "Visuel",
                EmployeeCode = "EXIST"
            };

            _programInterfaceMock
                .Setup(x => x.ProgramExist(programDto.Title))
                .Returns(false);

            _programInterfaceMock
                .Setup(x => x.CreateProgram(It.IsAny<Programs>()))
                .Returns(new Programs());

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };
            var response = await _client.PostAsJsonAsync("/api/Program/program", programDto, jsonOptions);


            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task CreateProgram_Returns400_WhenBodyIsNull()
        {
            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));
            var response = await _client.PostAsJsonAsync<ProgramDto>("/api/Program/program", null);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task CreateProgram_Returns400_WhenMissingAttributes()
        {
            // Arrange
            var programDto = new ProgramDto { Title = "Nouveau Programme" };

            _programInterfaceMock
                .Setup(x => x.ProgramExist(programDto.Title))
                .Returns(false);

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var response = await _client.PostAsJsonAsync("/api/Program/program", programDto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task CreateProgram_Returns409_WhenProgramAlreadyExists()
        {
            // Arrange
            var programDto = new ProgramDto
            {
                Title = "Ancien Programme",
                ProgramName = "PE",
                Descriptions = "Lorem ipsum",
                Grade = Grade.Bachelor,
                Department = "Sciences",
                Faculty = "SVT",
                EmployeeCode = "EXIST"
            };

            _programInterfaceMock
                .Setup(x => x.ProgramExist(programDto.Title))
                .Returns(true);
            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };
            var response = await _client.PostAsJsonAsync("/api/Program/program", programDto, jsonOptions);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Conflict);   // conflit avec l'existant, et non plus 422
        }

        [Fact]
        public async Task CreateProgram_DatabaseFails_Returns500_InTheCommonFormat()
        {
            // Arrange
            var programDto = new ProgramDto
            {
                Title = "Nouveau Programme",
                ProgramName = "NP",
                Descriptions = "Lorem ipsum",
                Grade = Grade.Master,
                Department = "Psychologie",
                Faculty = "Psycho",
                EmployeeCode = "EXIST"
            };

            _programInterfaceMock
                .Setup(x => x.ProgramExist(programDto.Title))
                .Returns(false);

            _programInterfaceMock
                .Setup(x => x.CreateProgram(It.IsAny<Programs>()))
                .Throws(new InvalidOperationException("base indisponible"));   // une vraie panne lève une exception

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Admin));

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };
            var response = await _client.PostAsJsonAsync("/api/Program/program", programDto, jsonOptions);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeFalse();
            body.GetProperty("message").GetString().Should().NotContain("base indisponible");
        }

        // ── GET /api/Program/programs ─────────────────────────────────────────

        [Fact]
        public async Task GetPrograms_Returns200_WithListOfPrograms()
        {
            // Arrange
            var programs = new List<Programs>
            {
                new Programs { Title = "Prog1" },
                new Programs { Title = "Prog2" },
            };

            _programInterfaceMock
                .Setup(x => x.GetPrograms())
                .Returns(programs);

            // Act
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };

            var response = await _client.GetAsync("/api/Program/programs");
            var result = await response.Content.ReadFromJsonAsync<List<ProgramDto>>(jsonOptions);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            result.Should().HaveCount(2);
        }

        [Fact]
        public async Task GetPrograms_Returns200_WithEmptyList_WhenNoProgramsExist()
        {
            _programInterfaceMock
                .Setup(x => x.GetPrograms())
                .Returns(new List<Programs>());

            var response = await _client.GetAsync("/api/Program/programs");
            var result = await response.Content.ReadFromJsonAsync<List<ProgramDto>>();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            result.Should().BeEmpty();
        }

        // ── GET /api/Program/programs/{grade} ─────────────────────────────────

        [Theory]
        [InlineData(Grade.Bachelor)]
        [InlineData(Grade.Master)]
        [InlineData(Grade.Doctorate)]
        public async Task GetProgramsByGrade_Returns200_ForValidGrade(Grade grade)
        {
            // Arrange
            _programInterfaceMock
                .Setup(x => x.GetProgramsByGrade(grade))
                .Returns(new List<Programs> { new Programs { Title = "Test" } });

            // Act
            var response = await _client.GetAsync($"/api/Program/programs/{grade}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }


        // ── GET /api/Program/{permanentcode} ──────────────────────────────────

        [Fact]
        public async Task GetStudentPrograms_Returns200_WithEnrollmentInfo()
        {
            // Arrange
            var permanentCode = "DUPM9251200347";

            var userPrograms = new List<ProgEnrFinDto>
            {
                new ProgEnrFinDto { Title = "Prog1", Status = ApplicationStatus.Enrolled, HasFinished = false }
            };

            var programs = new List<Programs>
            {
                new Programs { Title = "Prog1" }
            };

            _userProgramInterfaceMock
                .Setup(x => x.GetStudentPrograms(permanentCode))
                .Returns(userPrograms);

            _programInterfaceMock
                .Setup(x => x.GetPrograms(It.IsAny<List<string>>()))
                .Returns(programs);

            _userInterfaceMock.Setup(x => x.StudentExists(permanentCode)).Returns(true);

            _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, nameof(UserRole.Student));
            _client.DefaultRequestHeaders.Add(TestAuthHandler.CodeHeader, permanentCode);


            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() }
            };

            // Act
            var response = await _client.GetAsync($"/api/Program/{permanentCode}");
            var result = await response.Content.ReadFromJsonAsync<List<ProgramDto>>(jsonOptions);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            result.Should().HaveCount(1);
            result![0].Status.Should().Be(ApplicationStatus.Enrolled);
            result![0].HasFinished.Should().BeFalse();
        }
    }
}