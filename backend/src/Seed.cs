using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB
{
    public class Seed
    {
        private readonly DataContext dataContext;

        public Seed(DataContext context)
        {
            this.dataContext = context;
        }
        public void SeedDataContext()
        {
            if (dataContext.Employees.Any(e => e.Code == "ADMIN-DEMO"))
                return;

            dataContext.Employees.Add(new Employees
            {
                Code = "ADMIN-DEMO",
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
                Pwd = "hashed_password_here",
                Sexe = 'M',
                StreetAddress = "123 rue Demo, Montréal, QC",
                UserRole = UserRole.Admin,
                IsDemo = true
            });

            if (dataContext.Employees.Any(e => e.Code == "PROFESSOR-DEMO"))
                return;

            dataContext.Employees.Add(new Employees
            {
                Code = "PROFESSOR-DEMO",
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
                Pwd = "hashed_password_here",
                Sexe = 'M',
                StreetAddress = "456 rue Demo, Montréal, QC",
                UserRole = UserRole.Professor,
                IsDemo = true
            });

            if (dataContext.Users.Any(e => e.PermanentCode == "STUDENT-DEMO"))
                return;

            dataContext.Users.Add(new Users
            {
                PermanentCode = "STUDENT-DEMO",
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
                Pwd = "hashed_password_here",
                Sexe = 'M',
                StreetAddress = "789 rue Demo, Montréal, QC",
                UserRole = UserRole.Student,
                IsDemo = true
            });

            dataContext.SaveChanges();
        }
    }
}