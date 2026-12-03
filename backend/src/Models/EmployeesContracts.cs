namespace MyUAAcademiaB.Models
{
    public class EmployeesContracts
    {
        public string EmpCode { get; set; }
        public Employees Employee { get; set; }
        public string ContractCode { get; set; }
        public Contracts Contract { get; set; }
        public DateOnly RealStartingDate { get; set; }
        public DateOnly? RealEndDate { get; set; }
        public string RealSalary { get; set; }

        // Attribution dans le système (distincte de Contracts.StartingDate et de RealStartingDate)
        public DateTime AssignedAt { get; set; }
        public string AssignedByCode { get; set; }
        public Employees? AssignedBy { get; set; }
    }
}
