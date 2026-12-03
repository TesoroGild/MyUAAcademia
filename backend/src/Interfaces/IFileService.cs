using MyUAAcademiaB.Dto;

namespace MyUAAcademiaB.Interfaces
{
    public interface IFileService
    {
        Task<string> SaveFileAsync(IFormFile file, string folder, string code, string fileType);
        List<FilesDto> GetFiles(string code, string folder);
        Task<bool> DeleteFileAsync(string path);
        string? GetAdmissionFilePath(string code, string fileName);
        bool IsAcceptable(IFormFile file);
        // Supprime Uploads/StudentsAdmission/{code} (inscription annulée)
        void DeleteAdmissionFolder(string code);
    }
}
