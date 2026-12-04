using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Models;

namespace units.Helper
{
    // Régression : le statut légal n'était jamais enregistré à la création, ni renvoyé dans les détails d'un employé
    public class MappingProfilesTests
    {
        private readonly IMapper _mapper = new MapperConfiguration(
            cfg => cfg.AddProfile<MappingProfiles>(), NullLoggerFactory.Instance).CreateMapper();

        [Fact]
        public void EmployeeCreation_KeepsLegalStatus()
        {
            var employee = _mapper.Map<Employees>(new EmployeeTCDto { BirthDay = "1985-09-02", EmpStatus = LegalStatus.WorkPermit });

            employee.LegalStatus.Should().Be(LegalStatus.WorkPermit);
        }

        [Fact]
        public void EmployeeDetails_ExposeLegalStatusAsUserStatus()
        {
            var dto = _mapper.Map<EmployeeTDDto>(new Employees { Code = "EMP-1", LegalStatus = LegalStatus.Citizen });

            dto.UserStatus.Should().Be(LegalStatus.Citizen);
        }

        [Fact]
        public void StudentCreation_KeepsLegalStatus()
        {
            var student = _mapper.Map<Users>(new UserTCDto { UserStatus = LegalStatus.StudyPermit });

            student.LegalStatus.Should().Be(LegalStatus.StudyPermit);
        }

        [Fact]
        public void EmployeeDetails_BirthDayIsIso()
        {
            var dto = _mapper.Map<EmployeeTDDto>(new Employees { Code = "EMP-1", BirthDay = new DateOnly(1985, 9, 2) });

            dto.BirthDay.Should().Be("1985-09-02");
        }
    }
}