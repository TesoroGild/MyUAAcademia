using System.ComponentModel.DataAnnotations;

namespace MyUAAcademiaB.Models
{
    public class SStudentEltToUpdate
    {
        public string PermanentCode { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Pwd { get; set; }

        [Range(100000000, 999999999, ErrorMessage = "Le NAS doit contenir 9 chiffres.")]
        public int? Nas { get; set; }
    }
}
