using FluentAssertions;
using integrations.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Interfaces;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace integrations.Controllers
{
    public class BillControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly Mock<IBillInterface> _bills = new();
        private readonly Mock<IUserInterface> _users = new();

        public BillControllerTests(CustomWebApplicationFactory factory)
        {
            _users.Setup(x => x.StudentExists("STU-1")).Returns(true);
            _client = factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.AddScoped<IBillInterface>(_ => _bills.Object);
                s.AddScoped<IUserInterface>(_ => _users.Object);
            })).CreateClient();
        }

        private Task<HttpResponseMessage> Pay(string permanentCode = "STU-1")
        {
            var req = TestRequests.Create(HttpMethod.Put, "/api/Bill/pay", "Cashier", code: "CAI-1");
            req.Content = JsonContent.Create(new { permanentCode, sessionStudy = "Automne", yearStudy = "2026", amountPaid = 1000 });
            return _client.SendAsync(req);
        }

        [Fact]
        public async Task Pay_Success_ConfirmsInTheCommonFormat()
        {
            _bills.Setup(x => x.PayTheBill(It.IsAny<BillToUpdateDto>())).ReturnsAsync(1);

            var response = await Pay();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("success").GetBoolean().Should().BeTrue();
            body.GetProperty("message").GetString().Should().Be("Paiement enregistré.");
        }

        // Aucune facture pour cette session : 404 avec un message, et non plus un 500 « Erreur lors du paiement »
        [Fact]
        public async Task Pay_NoBillForThatSession_Returns404()
        {
            _bills.Setup(x => x.PayTheBill(It.IsAny<BillToUpdateDto>())).ReturnsAsync(0);

            var response = await Pay();

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString()
                .Should().Be("Aucune facture pour cette session et cette année.");
        }

        [Fact]
        public async Task Pay_UnknownStudent_Returns404_AndPaysNothing()
        {
            var response = await Pay("GONE-1");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            _bills.Verify(x => x.PayTheBill(It.IsAny<BillToUpdateDto>()), Times.Never);
        }
    }
}
