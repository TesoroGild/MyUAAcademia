using MyUAAcademiaB.Data;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System;

namespace MyUAAcademiaB.Services
{
    public class FileService : IFileService
    {
        private readonly string _basePath = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");
        private readonly DataContext _context;

        public FileService(DataContext context)
        {
            _context = context;
        }

        // Dossier des pièces d'admission d'un candidat (aussi utilisé par les dossiers démo)
        public static string AdmissionFolderOf(string code) =>
            Path.Combine(Directory.GetCurrentDirectory(), "Uploads", "StudentsAdmission", Path.GetFileName(code));

        public async Task<string> SaveFileAsync(IFormFile file, string folder, string code, string filetype)
        {
            var basePath = Path.Combine(Directory.GetCurrentDirectory(), "Uploads/" + folder);
            var fileCode = Guid.NewGuid().ToString("N");
            var fileName = Path.GetFileName(file.FileName);
            var fullPath = Path.Combine(basePath, code, fileName);

            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            var fileInfos = new StudentFiles
            {
                FileCode = fileCode,
                StudentCode = code,
                FileName = fileName,
                ContentType = file.ContentType,
                FileType = filetype,
                UploadedAt = DateTime.UtcNow
            };

            _context.StudentFiles.Add(fileInfos);
            await _context.SaveChangesAsync();

            return fileName;
        }

        public List<FilesDto> GetFiles(string code, string folder)
        {
            var folderPath = Path.Combine(Directory.GetCurrentDirectory(), "Uploads/" + folder, code);

            if (!Directory.Exists(folderPath))
                return [];

            var files = Directory.GetFiles(folderPath)
                .Select(file => new FilesDto
                {
                    FileName = Path.GetFileName(file),
                    Url = $"~/Uploads/{folder}/{code}/{Path.GetFileName(file)}"
                })
                .ToList();

            return files;

        }

        public Task<bool> DeleteFileAsync(string path)
        {
            var fullPath = Path.Combine(_basePath, path);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }

        public string? GetAdmissionFilePath(string code, string fileName)
        {
            var folder = Path.GetFullPath(Path.Combine(_basePath, "StudentsAdmission", Path.GetFileName(code)));
            var fullPath = Path.GetFullPath(Path.Combine(folder, Path.GetFileName(fileName)));

            if (!fullPath.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                return null;

            return File.Exists(fullPath) ? fullPath : null;
        }

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
            { ".pdf", ".jpg", ".jpeg", ".png" };

        private const long MaxFileSize = 5 * 1024 * 1024;

        public void DeleteAdmissionFolder(string code)
        {
            var root = Path.GetFullPath(Path.Combine(_basePath, "StudentsAdmission"));
            var folder = Path.GetFullPath(Path.Combine(root, Path.GetFileName(code)));

            // Jamais en dehors de StudentsAdmission, ni le dossier lui-même (code vide, « . » ou « .. »)
            if (!folder.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return;
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }

        public bool IsAcceptable(IFormFile file) =>
            file.Length > 0
            && file.Length <= MaxFileSize
            && AllowedExtensions.Contains(Path.GetExtension(Path.GetFileName(file.FileName)));
    }
}
