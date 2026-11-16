using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Models
{
    public class Contracts
    {
        public string Availability { get; set; } //Semaine
        public string BaseSalary { get; set; } //Annuel
        public string Code { get; set; }
        public string Department { get; set; }
        public string Description { get; set; }
        public DateOnly? EndingDate { get; set; }
        public string Faculty { get; set; }
        public string JobTitle { get; set; }
        public string MaximumWage { get; set; }
        public int MinimumWage { get; set; }
        public int NumberOfHours { get; set; }
        public DateOnly StartingDate { get; set; }
        public EmploymentType TypeOfEmployment { get; set; }
        public OfferType TypeOfOffer { get; set; }
        public WorkShift WorkShift { get; set; } //jour
        public ICollection<EmployeesContracts> EmployeesContracts { get; set; }
    }
}









