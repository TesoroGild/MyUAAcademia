namespace MyUAAcademiaB.Models
{
    // Connexions démo réussies, par jour (heure de Toronto) et par rôle démo (admin, director, secretary, professor, student)
    public class DemoLoginDaily
    {
        public DateOnly Day { get; set; }
        public string Role { get; set; }
        public int Count { get; set; }
    }
}
