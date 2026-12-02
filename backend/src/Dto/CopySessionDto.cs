namespace MyUAAcademiaB.Dto
{
    public class CopySessionDto
    {
        public string FromSession { get; set; }
        public string FromYear { get; set; }
        public string ToSession { get; set; }
        public string ToYear { get; set; }
        public bool KeepProfessors { get; set; } = true;
    }
}