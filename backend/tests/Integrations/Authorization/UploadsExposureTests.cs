using FluentAssertions;
using integrations.Helpers;
using System.Net;

namespace integrations.Authorization
{
    public class UploadsExposureTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
    {
        private static readonly string UploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");
        private readonly string _code = "T-" + Guid.NewGuid().ToString("N");
        private readonly string _publicFolder = "TestPublic-" + Guid.NewGuid().ToString("N");
        private readonly HttpClient _client;

        public UploadsExposureTests(CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();

            var admission = Path.Combine(UploadsRoot, "StudentsAdmission", _code);
            Directory.CreateDirectory(admission);
            File.WriteAllText(Path.Combine(admission, "id.pdf"), "%PDF-1.4");

            var pub = Path.Combine(UploadsRoot, _publicFolder);
            Directory.CreateDirectory(pub);
            File.WriteAllText(Path.Combine(pub, "photo.png"), "png");
        }

        public void Dispose()
        {
            foreach (var dir in new[] { Path.Combine(UploadsRoot, "StudentsAdmission", _code), Path.Combine(UploadsRoot, _publicFolder) })
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        [Fact]
        public async Task OtherUploads_AreStillServed()
        {
            var response = await _client.GetAsync($"/Uploads/{_publicFolder}/photo.png");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Theory]
        [Trait("Category", "Security")]
        [InlineData("/Uploads/StudentsAdmission/{0}/id.pdf")]
        [InlineData("/uploads/studentsadmission/{0}/id.pdf")]
        public async Task AdmissionFolder_IsNeverServedDirectly(string pathTemplate)
        {
            var response = await _client.GetAsync(string.Format(pathTemplate, _code));

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }
}