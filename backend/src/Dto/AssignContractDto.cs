namespace MyUAAcademiaB.Dto
{
    // Attribuer un poste à un employé (dates réelles ; RealEndDate vide = sans date de fin)
    public class AssignContractDto
    {
        public string ContractCode { get; set; }
        public DateOnly RealStartingDate { get; set; }
        public DateOnly? RealEndDate { get; set; }
        public string RealSalary { get; set; }
    }
}
