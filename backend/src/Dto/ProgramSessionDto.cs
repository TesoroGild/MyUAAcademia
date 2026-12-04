using System.ComponentModel.DataAnnotations;

namespace MyUAAcademiaB.Dto
{
    // Séances d'un programme pour une session précise : ("Informatique", "Hiver", "2027")
    public class ProgramSessionDto
    {
        [Required(ErrorMessage = "Le programme est obligatoire.")]
        public string ProgramTitle { get; set; }

        [Required(ErrorMessage = "La session est obligatoire.")]
        public string SessionCourse { get; set; }

        [Required(ErrorMessage = "L'année de la session est obligatoire.")]
        public string YearCourse { get; set; }
    }
}
