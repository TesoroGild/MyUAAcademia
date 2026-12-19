namespace MyUAAcademiaB.Dto
{
    // Modification d'une salle : celle visée (ClasseName), et ce qui change (absent = inchangé).
    // Pas de créateur : il ne change pas.
    public class ClasseUpdateDto
    {
        public string ClasseName { get; set; } = "";
        public int? Capacity { get; set; }
        public string? TypeOfClasse { get; set; }
    }
}
