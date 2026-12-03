namespace MyUAAcademiaB.Dto
{
    // Suspendre (true) ou réactiver (false) l'accès d'un employé
    public class SuspendEmployeeDto
    {
        public string Code { get; set; }
        public bool IsSuspended { get; set; }
    }
}