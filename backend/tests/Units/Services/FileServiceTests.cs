using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Services;

namespace units.Services
{
    public class FileServiceTests : IDisposable
    {
        private static readonly string AdmissionRoot =
            Path.Combine(Directory.GetCurrentDirectory(), "Uploads", "StudentsAdmission");

        private readonly string _code = "T-" + Guid.NewGuid().ToString("N");
        private readonly string _otherCode = "T-" + Guid.NewGuid().ToString("N");
        private readonly FileService _sut;

        public FileServiceTests()
        {
            var ctx = new DataContext(new DbContextOptionsBuilder<DataContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            _sut = new FileService(ctx);
        }

        public void Dispose()
        {
            foreach (var code in new[] { _code, _otherCode })
            {
                var folder = Path.Combine(AdmissionRoot, code);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        private string CreateFile(string code, string name)
        {
            var folder = Path.Combine(AdmissionRoot, code);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, name);
            File.WriteAllText(path, "contenu");
            return Path.GetFullPath(path);
        }

        private static FormFile Form(string fileName, long length) =>
            new(new MemoryStream(new byte[Math.Max(length, 1)]), 0, length, "f", fileName)
            {
                Headers = new HeaderDictionary(),
                ContentType = "application/pdf"
            };

        // ── GetAdmissionFilePath ──────────────────────────────────────────────

        [Fact]
        public void GetAdmissionFilePath_ExistingFile_ReturnsItsFullPath()
        {
            var expected = CreateFile(_code, "id.pdf");

            _sut.GetAdmissionFilePath(_code, "id.pdf").Should().Be(expected);
        }

        [Fact]
        public void GetAdmissionFilePath_MissingFile_ReturnsNull()
        {
            Directory.CreateDirectory(Path.Combine(AdmissionRoot, _code));

            _sut.GetAdmissionFilePath(_code, "absent.pdf").Should().BeNull();
        }

        // Sécurité : un nom avec ../ ne doit jamais sortir du dossier de l'étudiant
        [Fact]
        [Trait("Category", "Security")]
        public void GetAdmissionFilePath_TraversalInFileName_NeverReachesAnotherFolder()
        {
            CreateFile(_otherCode, "secret.pdf");
            Directory.CreateDirectory(Path.Combine(AdmissionRoot, _code));
            var sep = Path.DirectorySeparatorChar;

            _sut.GetAdmissionFilePath(_code, $"..{sep}{_otherCode}{sep}secret.pdf").Should().BeNull();
            _sut.GetAdmissionFilePath(_code, $"..{sep}..{sep}appsettings.json").Should().BeNull();
        }

        [Fact]
        [Trait("Category", "Security")]
        public void GetAdmissionFilePath_FileOfAnotherStudent_IsNotReachable()
        {
            CreateFile(_otherCode, "id.pdf");
            Directory.CreateDirectory(Path.Combine(AdmissionRoot, _code));

            _sut.GetAdmissionFilePath(_code, "id.pdf").Should().BeNull();
        }

        // ── IsAcceptable ──────────────────────────────────────────────────────

        [Theory]
        [InlineData("a.pdf", 1, true)]
        [InlineData("a.PDF", 1, true)]
        [InlineData("a.jpg", 1, true)]
        [InlineData("a.jpeg", 1, true)]
        [InlineData("a.png", 1, true)]
        [InlineData("a.exe", 1, false)]
        [InlineData("a", 1, false)]
        [InlineData("a.pdf.exe", 1, false)]
        [InlineData("a.pdf", 0, false)]
        [InlineData("a.pdf", 5 * 1024 * 1024, true)]
        [InlineData("a.pdf", 5 * 1024 * 1024 + 1, false)]
        [InlineData("../../x.pdf", 1, true)] // le chemin est ignoré, seule l'extension du nom compte
        public void IsAcceptable_Rules(string fileName, long length, bool expected) =>
            _sut.IsAcceptable(Form(fileName, length)).Should().Be(expected);

        // ── SaveFileAsync ─────────────────────────────────────────────────────

        // Régression : un nom de fichier envoyé par le client ne doit jamais sortir du dossier de l'étudiant
        [Fact]
        [Trait("Category", "Security")]
        public async Task SaveFileAsync_FileNameWithTraversal_IsStoredInsideTheStudentFolder()
        {
            var saved = await _sut.SaveFileAsync(Form("../../evil.pdf", 3), "StudentsAdmission", _code, "Preuve");

            saved.Should().Be("evil.pdf");
            File.Exists(Path.Combine(AdmissionRoot, _code, "evil.pdf")).Should().BeTrue();
            File.Exists(Path.Combine(AdmissionRoot, "evil.pdf")).Should().BeFalse();
            File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Uploads", "evil.pdf")).Should().BeFalse();
        }
    }
}