using MyUAAcademiaB.Data;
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
                EmpStatus = "Citizen",
                BirthDay = new DateOnly(1990, 10, 1),
                UserStatus = "0",
                FirstName = "Demo",
                IsValidated = true,
                LastName = "Admin",
                Nas = 987987987,
                Nationality = "Canadian",
                PersonalEmail = "admin@demo.ca",
                PhoneNumber = "5149876543",
                ProfessionalEmail = "admin.demon@myua.ca",
                Pwd = "hashed_password_here",
                Sexe = 'M',
                StreetAddress = "123 rue Demo, Montréal, QC",
                UserRole = "admin",
                IsDemo = true
            });

            dataContext.SaveChanges();
        }
    }
}