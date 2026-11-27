using MyUAAcademiaB.Enums;
using System.Text.Json.Serialization;

namespace MyUAAcademiaB.Dto
{
    public class ApplicationCountsDto
    {
        public int Total { get; set; }
        public int Pending { get; set; }
        public int Accepted { get; set; }
        public int Enrolled { get; set; }
        public int Refused { get; set; }
        public int Declined { get; set; }

        [JsonIgnore] public DateTime? FirstAppliedAt { get; set; }   // clé de tri, pas envoyée au front

        public static ApplicationCountsDto From(IEnumerable<ApplicationStatus> statuses)
        {
            var l = statuses.ToList();
            return new ApplicationCountsDto
            {
                Total = l.Count,
                Pending = l.Count(s => s == ApplicationStatus.Pending),
                Accepted = l.Count(s => s == ApplicationStatus.Accepted),
                Enrolled = l.Count(s => s == ApplicationStatus.Enrolled),
                Refused = l.Count(s => s == ApplicationStatus.Refused),
                Declined = l.Count(s => s == ApplicationStatus.Declined)
            };
        }
    }
}
