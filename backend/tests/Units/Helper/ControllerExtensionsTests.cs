using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Helper;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace units.Helper
{
    // Format unique des réponses : { success: false, code?, message, errors? } et { success: true, message }
    public class ControllerExtensionsTests
    {
        private class AnyController : ControllerBase { }
        private static readonly AnyController C = new();

        private static readonly JsonSerializerOptions WebWithAccents = new(JsonSerializerOptions.Web)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static string Json(object value) =>
            JsonSerializer.Serialize(value, WebWithAccents);

        [Fact]
        public void Errors_HaveTheirStatus_AndTheCommonBody()
        {
            ((ObjectResult)C.BadRequestError("a")).StatusCode.Should().Be(400);
            ((ObjectResult)C.UnauthorizedError("a")).StatusCode.Should().Be(401);
            ((ObjectResult)C.Forbidden("NOT_OWNER", "a")).StatusCode.Should().Be(403);
            ((ObjectResult)C.NotFoundError("a")).StatusCode.Should().Be(404);
            ((ObjectResult)C.ConflictError("a")).StatusCode.Should().Be(409);

            ((ObjectResult)C.NotFoundError("Étudiant introuvable.")).Value.Should().Be(new ApiError("Étudiant introuvable."));
        }

        [Fact]
        public void ApiError_OmitsCodeAndErrors_WhenAbsent()
        {
            Json(new ApiError("Salle introuvable.")).Should().Be("{\"message\":\"Salle introuvable.\",\"success\":false}");
        }

        [Fact]
        public void ApiError_WritesCodeAndErrors_WhenPresent()
        {
            var json = Json(new ApiError("m", "NOT_OWNER", new { permanentCodes = new[] { "STU-1" } }));

            json.Should().Contain("\"code\":\"NOT_OWNER\"").And.Contain("\"errors\":{\"permanentCodes\":[\"STU-1\"]}");
        }

        [Fact]
        public void Done_Returns200_WithSuccessTrue()
        {
            var result = (OkObjectResult)C.Done("Paiement enregistré.");

            Json(result.Value!).Should().Be("{\"message\":\"Paiement enregistré.\",\"success\":true}");
        }

        [Theory]
        [InlineData(2, "S1, S2")]
        [InlineData(5, "S1, S2, S3, S4, S5")]
        [InlineData(6, "S1, S2, S3, S4, S5 et 1 autre")]
        [InlineData(8, "S1, S2, S3, S4, S5 et 3 autres")]
        public void ListForMessage_ShowsTheFirstFive(int count, string expected)
        {
            var items = Enumerable.Range(1, count).Select(i => $"S{i}").ToList();

            ControllerExtensions.ListForMessage(items).Should().Be(expected);
        }
    }
}
