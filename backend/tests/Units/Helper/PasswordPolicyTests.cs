using FluentAssertions;
using MyUAAcademiaB.Helper;

namespace units.Helper
{
    public class PasswordPolicyTests
    {
        [Theory]
        [InlineData("", false)]
        [InlineData("123456789", false)]
        [InlineData("1234567890", true)]
        [InlineData("un mot de passe nettement plus long", true)]
        public void IsValid_Boundaries(string pwd, bool expected) =>
            PasswordPolicy.IsValid(pwd).Should().Be(expected);

        [Fact]
        public void Message_MentionsTheMinimumLength() =>
            PasswordPolicy.Message.Should().Contain(PasswordPolicy.MinLength.ToString());
    }
}