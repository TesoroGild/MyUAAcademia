using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class ContractTCDto
    {
        public string Availability { get; set; }
        public string BaseSalary { get; set; }
        public string? Code { get; set; }
        public string Department { get; set; }
        public string Description { get; set; }
        public DateOnly? EndingDate { get; set; }
        public string Faculty { get; set; }
        public string JobTitle { get; set; }
        public int MaximumWage { get; set; }
        public int MinimumWage { get; set; }
        public int NumberOfHours { get; set; }
        public DateOnly StartingDate { get; set; }
        public EmploymentType TypeOfEmployment { get; set; }
        public OfferType TypeOfOffer { get; set; }
        public WorkShift WorkShift { get; set; }
        public UserRole? GrantedRole { get; set; }
    }
}