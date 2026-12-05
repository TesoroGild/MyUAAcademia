using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Repository
{
    public class UserProgramRepository : IUserProgramInterface
    {
        private readonly DataContext _context;
        public UserProgramRepository(DataContext context)
        {
            _context = context;
        }

        /*CREATE*/
        public UserProgramEnrollment RegisterAStudentToAProgram(UserProgramEnrollment userProgramToRegister)
        {
            _context.Add(userProgramToRegister);
            _context.SaveChanges();
            return userProgramToRegister;
        }

        /*READ*/
        public ICollection<string> GetStudentsInTheProgram(string progTitle)
        {
            return _context.UserProgramEnrollments
                .Where(up => up.Title == progTitle && up.Status == ApplicationStatus.Enrolled)
                .Select(up => up.PermanentCode)
                .ToList();
        }

        public ICollection<UserProgramEnrollment> GetStudentsRegistered()
        {
            return _context.UserProgramEnrollments.OrderBy(upe => upe.EnrollmentDate)
                .ToList();
        }

        public List<ProgEnrFinDto> GetStudentPrograms(string permanentcode)
        {
            return _context.UserProgramEnrollments.Where(up => up.PermanentCode == permanentcode)
                .Select(up => new ProgEnrFinDto
                {
                    Title = up.Title,
                    Status = up.Status,
                    AppliedAt = up.AppliedAt,
                    ReviewedAt = up.ReviewedAt,
                    RespondedAt = up.RespondedAt,
                    RefusalReason = up.RefusalReason,
                    HasFinished = up.HasFinished
                })
                .ToList();
        }

        public List<UserProgramEnrollment> GetEnrollments(string permanentCode, IEnumerable<string> titles) =>
            _context.UserProgramEnrollments
                .Where(e => e.PermanentCode == permanentCode && titles.Contains(e.Title))
                .Include(e => e.Programs)
                .ToList();

        public int Save() => _context.SaveChanges();

        public Dictionary<string, List<StudentProgramSummaryDto>> GetStudentProgramSummaries()
        {
            var rows = _context.UserProgramEnrollments
                .Select(e => new
                {
                    e.PermanentCode,
                    e.AppliedAt,
                    Summary = new StudentProgramSummaryDto
                    {
                        Title = e.Title,
                        ProgramName = e.Programs.ProgramName,
                        Grade = e.Programs.Grade,
                        Faculty = e.Programs.Faculty,
                        Department = e.Programs.Department,
                        Status = e.Status,
                        HasFinished = e.HasFinished
                    }
                })
                .ToList();

            return rows
                .GroupBy(r => r.PermanentCode)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderBy(r => r.Summary.Status == ApplicationStatus.Enrolled ? 0 : 1)
                          .ThenBy(r => r.AppliedAt)
                          .Select(r => r.Summary)
                          .ToList());
        }

        public Dictionary<string, ApplicationCountsDto> GetApplicationCounts()
        {
            var rows = _context.UserProgramEnrollments
                .GroupBy(e => e.PermanentCode)
                .Select(g => new
                {
                    Code = g.Key,
                    Total = g.Count(),
                    Pending = g.Count(e => e.Status == ApplicationStatus.Pending),
                    Accepted = g.Count(e => e.Status == ApplicationStatus.Accepted),
                    Enrolled = g.Count(e => e.Status == ApplicationStatus.Enrolled),
                    Refused = g.Count(e => e.Status == ApplicationStatus.Refused),
                    Declined = g.Count(e => e.Status == ApplicationStatus.Declined),
                    First = g.Min(e => e.AppliedAt)
                })
                .ToList();

            return rows.ToDictionary(
                r => r.Code,
                r => new ApplicationCountsDto
                {
                    Total = r.Total,
                    Pending = r.Pending,
                    Accepted = r.Accepted,
                    Enrolled = r.Enrolled,
                    Refused = r.Refused,
                    Declined = r.Declined,
                    FirstAppliedAt = r.First
                },
                StringComparer.OrdinalIgnoreCase);
        }

        public bool IsDemoStudent(string permanentCode) =>
            _context.Users.Any(u => u.PermanentCode.ToUpper() == permanentCode.ToUpper() && u.IsDemo);

        public void AddApplications(List<UserProgramEnrollment> applications)
        {
            _context.UserProgramEnrollments.AddRange(applications);
            _context.SaveChanges();
        }


        /*UPDATE*/


        /*DELETE*/
        public bool DeleteStudent(string permanentCode)
        {
            var studentProgram = GetStudentPrograms(permanentCode);
            if (studentProgram != null)
            {
                foreach (ProgEnrFinDto sp in studentProgram)
                {
                    var record = _context.UserProgramEnrollments.Find(permanentCode, sp.Title);
                    if (record != null)
                    {
                        _context.UserProgramEnrollments.Remove(record);
                    }
                }
                _context.SaveChanges();
                return true;
            }
            return false;
        }
    }
}
