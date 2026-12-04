using FluentAssertions;
using Microsoft.Extensions.Configuration;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace units.Services
{
    public class JwtServiceTests
    {
        private static JwtService BuildSut()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Key"] = "CleDeTestSuperSecreteMinimum32Caracteres!!",
                    ["Issuer"] = "MyUA-Test",
                    ["ExpiryHours"] = "2"
                })
                .Build();
            return new JwtService(config);
        }

        private static JwtSecurityToken Read(string token) => new JwtSecurityTokenHandler().ReadJwtToken(token);

        [Fact]
        public void GenerateToken_DemoAccount_ContainsIsDemoClaim()
        {
            var jwt = Read(BuildSut().GenerateToken("DEMO-ADM-001", UserRole.Admin, isDemo: true));
            jwt.Claims.Should().Contain(c => c.Type == "isDemo" && c.Value == "true");
        }

        [Fact]
        public void GenerateToken_NormalAccount_HasNoIsDemoClaim()
        {
            var jwt = Read(BuildSut().GenerateToken("ADMIN-1", UserRole.Admin, isDemo: false));
            jwt.Claims.Should().NotContain(c => c.Type == "isDemo");
        }

        [Theory]
        [InlineData(UserRole.Admin, "Admin")]
        [InlineData(UserRole.Student, "Student")]
        public void GenerateToken_RoleClaim_MatchesAuthorizeAttributeCasing(UserRole role, string expected)
        {
            var jwt = Read(BuildSut().GenerateToken("X", role, false));
            jwt.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == expected);
        }

        [Fact]
        public void GenerateResetToken_ExpiresInAboutTenMinutes_AndCarriesSubjectAndRole()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ResetKey"] = "CleDeResetDeTestSuperSecrete32Caracteres!!",
                    ["ResetIssuer"] = "MyUA-Reset-Test"
                })
                .Build();

            var jwt = Read(new JwtService(config).GenerateResetToken("PRO-1", UserRole.Professor));

            (jwt.ValidTo - DateTime.UtcNow).Should().BeCloseTo(TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(1));
            jwt.Subject.Should().Be("PRO-1");
            jwt.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == "Professor");
        }
    }
}
