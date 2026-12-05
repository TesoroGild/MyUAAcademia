namespace MyUAAcademiaB.Dto
{
    // Une session = un nom + une année ("Hiver", "2027") ; le nom seul ne suffit jamais
    public class SessionKeyDto
    {
        public string SessionCourse { get; set; }
        public string YearCourse { get; set; }
    }
}