using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using System.Text.Json.Serialization;

namespace MyUAAcademiaB.Dto
{
    public class StudentCoDto
    {
        public string PermanentCode { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public UserRole UserRole { get; set; }
        [JsonConverter(typeof(CamelCaseEnumConverter<StudentPhase>))]
        public StudentPhase? Phase { get; set; }
        public bool HasPendingResponse { get; set; }
    }
}
