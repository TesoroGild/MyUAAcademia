using FluentAssertions;
using integrations.Helpers;
using System.Net;

namespace integrations.Controllers
{
    // Comptes démo partagés entre visiteurs : le catalogue et les comptes/accès sont en lecture seule pour eux,
    // pour qu'aucun visiteur ne puisse casser la démo du suivant (un contrat terminé = un rôle démo qui ne se connecte plus).
    // L'autorisation passe avant le contrôleur : aucun repository n'est atteint, d'où l'absence de mocks.
    public class DemoReadOnlyRoutesTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public DemoReadOnlyRoutesTests(CustomWebApplicationFactory factory) => _client = factory.CreateClient();

        public static TheoryData<string, string> Routes => new()
        {
            // Catalogue
            { "POST", "/api/Classe/classes" },
            { "PUT", "/api/Classe/classes" },
            { "POST", "/api/ClasseCourse/classe-course" },
            { "POST", "/api/ClasseCourse/copy-session" },
            { "PUT", "/api/ClasseCourse/assign-prof-course" },
            { "PUT", "/api/ClasseCourse/add-remove-student" },   // réécrit toute la séance
            { "POST", "/api/Contract" },
            { "POST", "/api/Course/courses" },
            { "POST", "/api/Program/program" },
            // Comptes et accès
            { "POST", "/api/Employee/employee" },
            { "POST", "/api/Employee/DEMO-PRF-001/contracts" },
            { "PUT", "/api/Employee/DEMO-PRF-001/contracts/CT-1/end" },
            { "PUT", "/api/Employee/users" },
            { "PUT", "/api/Employee/suspend" },
            { "DELETE", "/api/User/delete/DEMO-STU-001" },
        };

        [Theory]
        [MemberData(nameof(Routes))]
        public async Task DemoAdmin_Returns403DemoAccount(string method, string url)
        {
            var req = TestRequests.Create(new HttpMethod(method), url, "Admin", demo: true);

            var response = await _client.SendAsync(req);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).Should().Contain("DEMO_ACCOUNT");
        }
    }
}
