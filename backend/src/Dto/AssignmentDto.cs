using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Dto
{
    public class AssignmentDto
    {
        public string EmpCode { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string ContractCode { get; set; }
        public string? JobTitle { get; set; }
        public string? Department { get; set; }
        public UserRole? GrantedRole { get; set; }
        public DateOnly RealStartingDate { get; set; }
        public DateOnly? RealEndDate { get; set; }
        public string RealSalary { get; set; }
        public DateTime AssignedAt { get; set; }
        public string AssignedByCode { get; set; }
        public AssignmentStatus Status { get; set; }
    }
}
