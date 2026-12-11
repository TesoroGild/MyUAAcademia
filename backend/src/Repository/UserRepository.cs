using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Repository
{
    public class UserRepository : IUserInterface
    {
        private readonly DataContext _context;
        private readonly IMapper _mapper;
        public UserRepository(DataContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public bool StudentExists(string permanentCode)
        {
            return _context.Users.Any(u => u.PermanentCode.Substring(0, u.PermanentCode.Length - 2) == permanentCode.Substring(0, permanentCode.Length - 2));
        }

        public bool AreDemoStudents(IEnumerable<string?> permanentCodes)
        {
            var codes = permanentCodes
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c!.ToUpper())
                .Distinct()
                .ToList();

            return _context.Users.Count(u => u.IsDemo && codes.Contains(u.PermanentCode.ToUpper())) == codes.Count;
        }

        /*CREATE*/
        public Users CreateStudent(Users student)
        {
            _context.Add(student);
            _context.SaveChanges();
            return student;
        }

        /*READ*/
        public bool UserExistsV1(string permanentCode, string email)
        {
            return _context.Users.Any(e => e.PermanentCode == permanentCode && e.PersonalEmail == email);
        }

        public ICollection<Users> GetStudents()
        {
            return _context.Users
                .Where(u => u.UserRole == UserRole.Student)
                .OrderBy(u => u.LastName)
                .ToList();
        }

        public ICollection<Users> GetStudentsV2()
        {
            return _context.Users
                .Where(u => u.UserRole == UserRole.Student)
                .OrderBy(u => u.LastName)
                .ToList();
        }

        public Users GetUserForReset(ResetCredentialsDto resetCredentials)
        {
            return _context.Users.SingleOrDefault(e => e.PermanentCode == resetCredentials.Code && e.PersonalEmail == resetCredentials.Email);
        }

        public ICollection<UserV3Dto> GetStudentsByCodes(ICollection<string> permanentCodes)
        {
            var students = _context.Users.Where(u => permanentCodes.Contains(u.PermanentCode))
                .ToList();
            return _mapper.Map<List<UserV3Dto>>(students);
        }

        public ICollection<Users> GetUsers()
        {
            return _context.Users
                .OrderBy(u => u.PermanentCode)
                .ToList();
        }

        public ICollection<Users> GetUsersByName(string userName)
        {
            return _context.Users.Where(u => u.LastName == userName || u.FirstName == userName)
                .OrderBy(u => u.PermanentCode)
                .ToList();
        }

        public Task<IDbContextTransaction> BeginTransactionAsync() => _context.Database.BeginTransactionAsync();

        public bool ProfessionalEmailExists(string email)
        {
            var e = email.ToLower();
            return _context.Users.Any(u => u.ProfessionalEmail.ToLower() == e)
                || _context.Employees.Any(x => x.ProfessionalEmail.ToLower() == e);
        }

        public Users GetUser(string permanentCode)
        {
            return _context.Users.Where(u => u.PermanentCode.ToUpper() == permanentCode.ToUpper())
                .FirstOrDefault();
        }

        //async
        //public ICollection<StudentFiles> GetStudentFiles(string permanentCode)
        //{
        //    //await
        //    return _context.StudentFiles
        //        .Where(f => f.StudentCode == permanentCode)
        //        .ToList ();
        //        //.ToListAsync();
        //}



        /*UPDATE*/
        public async Task<int> UpdatePasswordAsync(ResetPasswordCredentials resetPasswordCredentials)
        {//Employees - Users
            var employee = await _context.Users
                .FirstOrDefaultAsync(u => u.PermanentCode == resetPasswordCredentials.UserCode);

            if (employee == null)
                return 0; // utilisateur introuvable

            employee.Pwd = resetPasswordCredentials.NewPwd;
            //employee.UpdatedAt = DateTime.UtcNow;

            return await _context.SaveChangesAsync();
        }

        public Users UpdateStudentProfile(SStudentEltToUpdate eltToUpdate)
        {
            var student = GetUser(eltToUpdate.PermanentCode);

            if (student != null)
            {
                if (eltToUpdate.PhoneNumber != null) student.PhoneNumber = eltToUpdate.PhoneNumber;
                if (eltToUpdate.Nas.HasValue) student.Nas = eltToUpdate.Nas.Value;

                if (!string.IsNullOrWhiteSpace(eltToUpdate.Pwd))
                    student.Pwd = eltToUpdate.Pwd;

                if (!string.IsNullOrWhiteSpace(eltToUpdate.StreetAddress)) student.StreetAddress = eltToUpdate.StreetAddress.Trim();
                if (!string.IsNullOrWhiteSpace(eltToUpdate.PersonalEmail)) student.PersonalEmail = eltToUpdate.PersonalEmail.Trim();

                // Identité : le contrôleur ne laisse passer ces champs que pour le personnel
                if (!string.IsNullOrWhiteSpace(eltToUpdate.FirstName)) student.FirstName = eltToUpdate.FirstName.Trim();
                if (!string.IsNullOrWhiteSpace(eltToUpdate.LastName)) student.LastName = eltToUpdate.LastName.Trim();
                if (!string.IsNullOrWhiteSpace(eltToUpdate.Nationality)) student.Nationality = eltToUpdate.Nationality.Trim();
                if (eltToUpdate.BirthDay.HasValue) student.BirthDay = eltToUpdate.BirthDay.Value;
                if (eltToUpdate.Sexe.HasValue) student.Sexe = eltToUpdate.Sexe.Value;
                if (eltToUpdate.LegalStatus.HasValue) student.LegalStatus = eltToUpdate.LegalStatus.Value;
                if (eltToUpdate.NewProfessionalEmail != null) student.ProfessionalEmail = eltToUpdate.NewProfessionalEmail;

                _context.Users.Update(student);
                _context.SaveChanges();
            }
            return student;
        }

        /*DELETE*/
        public bool DeleteStudentTest(string permanentCode)
        {
            var student = GetUser(permanentCode);
            if (student != null)
            {
                _context.Users.Remove(student);
                _context.SaveChanges();
                return true;
            }
            return false;
        }
    }
}
