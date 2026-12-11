using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace units.Helper
{
    // Le compte admin n'a ni « Mot de passe oublié » ni écran de changement : son mot de passe passe par la configuration
    public class AdminPasswordBootstrapTests
    {
        private readonly Mock<IAuthService> _auth = new();

        public AdminPasswordBootstrapTests() =>
            _auth.Setup(x => x.HashPassword(It.IsAny<string>(), It.IsAny<string>()))
                 .Returns((string code, string pwd) => $"hash:{code}:{pwd}");

        private static DataContext ContextWith(params Employees[] employees)
        {
            var ctx = new DataContext(new DbContextOptionsBuilder<DataContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            ctx.Employees.AddRange(employees);
            ctx.SaveChanges();
            return ctx;
        }

        private static Employees Employee(string code, UserRole role, bool isDemo = false) => new()
        {
            Code = code,
            FirstName = "A",
            LastName = "B",
            Nationality = "N",
            PersonalEmail = "a@example.com",
            PhoneNumber = "+15145550123",
            ProfessionalEmail = code + "@myua.ca",
            Pwd = "ancien-hash",
            StreetAddress = "1 rue A",
            UserRole = role,
            IsDemo = isDemo
        };

        private static IConfiguration Config(string? code, string? newPassword) => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AdminPassword:Code"] = code,
                ["AdminPassword:NewPassword"] = newPassword
            }).Build();

        [Fact]
        public void Apply_RealAdmin_HashesWithTheCode()
        {
            using var ctx = ContextWith(Employee("emp1", UserRole.Admin));

            var result = AdminPasswordBootstrap.Apply(ctx, _auth.Object, Config("emp1", "NouveauMdp2026!"));

            result!.Value.Applied.Should().BeTrue();
            result.Value.Message.Should().NotContain("NouveauMdp2026!");   // jamais le mot de passe dans les logs
            ctx.Employees.Single().Pwd.Should().Be("hash:emp1:NouveauMdp2026!");
        }

        [Fact]
        public void Apply_NoNewPassword_DoesNothing()
        {
            using var ctx = ContextWith(Employee("emp1", UserRole.Admin));

            AdminPasswordBootstrap.Apply(ctx, _auth.Object, Config("emp1", null)).Should().BeNull();
            ctx.Employees.Single().Pwd.Should().Be("ancien-hash");
        }

        [Theory]
        [InlineData("emp2", UserRole.Professor, false, "NouveauMdp2026!")]   // pas un admin
        [InlineData("emp2", UserRole.Admin, true, "NouveauMdp2026!")]        // admin démo
        [InlineData("emp2", UserRole.Admin, false, "court")]                 // politique non respectée
        public void Apply_Refused_ChangesNothing(string code, UserRole role, bool isDemo, string newPassword)
        {
            using var ctx = ContextWith(Employee(code, role, isDemo));

            var result = AdminPasswordBootstrap.Apply(ctx, _auth.Object, Config(code, newPassword));

            result!.Value.Applied.Should().BeFalse();
            ctx.Employees.Single().Pwd.Should().Be("ancien-hash");
        }

        [Fact]
        public void Apply_MissingCode_ChangesNothing()
        {
            using var ctx = ContextWith(Employee("emp1", UserRole.Admin));

            AdminPasswordBootstrap.Apply(ctx, _auth.Object, Config(null, "NouveauMdp2026!"))!.Value.Applied.Should().BeFalse();
            ctx.Employees.Single().Pwd.Should().Be("ancien-hash");
        }
    }
}
