using FluentAssertions;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace tests.Unit.Services
{
    public class UserProgramServiceTests
    {
        private readonly UserProgramService _sut = new();

        // Helper — crée un DTO vide pour chaque test
        private UserProgramEnrollmentDto NewDto() => new UserProgramEnrollmentDto();

        [Fact]
        public void SetEstimatedDates_SetsEnrollmentDate_ToToday()
        {
            var dto = NewDto();
            var result = _sut.setEstimatedDates(dto, Grade.Bachelor);
            result.EnrollmentDate.Should().Be(DateOnly.FromDateTime(DateTime.Now));
        }

        [Theory]
        [InlineData(Grade.Doctorate, 4)]
        [InlineData(Grade.Bachelor, 3)]
        [InlineData(Grade.Master, 2)]
        [InlineData(Grade.Certificate, 2)]
        public void SetEstimatedDates_SetsCorrectEndDateEstimate_ByGrade(Grade grade, int expectedYears)
        {
            var dto = NewDto();
            var today = DateOnly.FromDateTime(DateTime.Now);

            var result = _sut.setEstimatedDates(dto, grade);

            result.EndDateEstimate.Should().Be(today.AddYears(expectedYears));
        }

        [Fact]
        public void SetEstimatedDates_ReturnsSameDto_NotANewObject()
        {
            // Vérifie que la méthode modifie et retourne le même objet
            // et non une copie — important pour éviter des bugs de référence
            var dto = NewDto();
            var result = _sut.setEstimatedDates(dto, Grade.Master);
            result.Should().BeSameAs(dto);
        }
    }
}
