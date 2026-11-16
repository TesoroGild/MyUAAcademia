using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using MyUAAcademiaB.Services;

namespace MyUAAcademiaB
{
    public class Seed(DataContext dataContext, IAuthService authService, IConfiguration config)
    {
        private readonly DataContext _dataContext = dataContext;
        private readonly IAuthService _authService = authService;

        public void SeedDataContext()
        {
            //ADMIN
            var adminCode = config["AdminCode"];
            var adminPassword = config["AdminPassword"];

            if (string.IsNullOrWhiteSpace(adminCode) || string.IsNullOrWhiteSpace(adminPassword))
            {
                return;
            }

            if (_dataContext.Employees.Any(e => e.Code == adminCode))
                return;

            _dataContext.Employees.Add(new Employees
            {
                Code = adminCode,
                LegalStatus = LegalStatus.Citizen,
                BirthDay = new DateOnly(1990, 10, 1),
                FirstName = "Demo",
                IsValidated = true,
                LastName = "Admin",
                Nas = 987987987,
                Nationality = "Canadian",
                PersonalEmail = "admin@demo.ca",
                PhoneNumber = "5149876543",
                ProfessionalEmail = "admin.demo@myua.ca",
                Pwd = _authService.HashPassword(adminCode, adminPassword),
                Sexe = 'M',
                StreetAddress = "123 rue Demo, Montréal, QC",
                UserRole = UserRole.Admin,
                IsDemo = true
            });

            //DIRECTOR
            var directorCode = config["DirectorCode"];
            var directorPassword = config["DirectorPassword"];

            if (string.IsNullOrWhiteSpace(directorCode) || string.IsNullOrWhiteSpace(directorPassword))
            {
                return;
            }

            if (_dataContext.Employees.Any(e => e.Code == directorCode))
                return;

            _dataContext.Employees.Add(new Employees
            {
                Code = directorCode,
                LegalStatus = LegalStatus.Citizen,
                BirthDay = new DateOnly(1990, 10, 1),
                FirstName = "Demo",
                IsValidated = true,
                LastName = "Director",
                Nas = 947628346,
                Nationality = "Canadian",
                PersonalEmail = "director@demo.ca",
                PhoneNumber = "5149876543",
                ProfessionalEmail = "director.demo@myua.ca",
                Pwd = _authService.HashPassword(directorCode, directorPassword),
                Sexe = 'F',
                StreetAddress = "123 rue Demo, Montréal, QC",
                UserRole = UserRole.Admin,
                IsDemo = true
            });

            //PROFESSOR
            var professorCode = config["ProfessorCode"];
            var professorPassword = config["ProfessorPassword"];

            if (string.IsNullOrWhiteSpace(professorCode) || string.IsNullOrWhiteSpace(professorPassword))
            {
                return;
            }

            if (_dataContext.Employees.Any(e => e.Code == professorCode))
                return;

            _dataContext.Employees.Add(new Employees
            {
                Code = professorCode,
                LegalStatus = LegalStatus.Citizen,
                BirthDay = new DateOnly(1990, 05, 13),
                FirstName = "Demo",
                IsValidated = true,
                LastName = "Professor",
                Nas = 524698317,
                Nationality = "Canadian",
                PersonalEmail = "professor@demo.ca",
                PhoneNumber = "5149357894",
                ProfessionalEmail = "professor.demo@myua.ca",
                Pwd = _authService.HashPassword(professorCode, professorPassword),
                Sexe = 'M',
                StreetAddress = "456 rue Demo, Montréal, QC",
                UserRole = UserRole.Professor,
                IsDemo = true
            });

            //STUDENT
            var studentCode = config["StudentCode"];
            var studentPassword = config["StudentPassword"];

            if (string.IsNullOrWhiteSpace(studentCode) || string.IsNullOrWhiteSpace(studentPassword))
            {
                return;
            }

            if (_dataContext.Users.Any(e => e.PermanentCode == studentCode))
                return;

            _dataContext.Users.Add(new Users
            {
                PermanentCode = studentCode,
                LegalStatus = LegalStatus.Citizen,
                BirthDay = new DateOnly(2004, 2, 21),
                FirstName = "Demo",
                IsValidated = true,
                LastName = "Student",
                Nas = 253697415,
                Nationality = "Canadian",
                PersonalEmail = "student@demo.ca",
                PhoneNumber = "5149876543",
                ProfessionalEmail = "student.demo@myua.ca",
                Pwd = _authService.HashPassword(studentCode, studentPassword),
                Sexe = '-',
                StreetAddress = "789 rue Demo, Montréal, QC",
                UserRole = UserRole.Student,
                IsDemo = true
            });

            _dataContext.SaveChanges();
        }
    }
}