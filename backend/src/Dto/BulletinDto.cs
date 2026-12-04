using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Dto
{
    public class BulletinDto
    {
        public string PermanentCode { get; set; }

        public double Grade { get; set; }
        public Mention? Mention { get; set; }

        public string Sigle { get; set; }
    }
}
