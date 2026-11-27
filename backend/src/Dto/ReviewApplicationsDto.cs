namespace MyUAAcademiaB.Dto
{
    public class ReviewApplicationsDto
    {
        public required string PermanentCode { get; init; }
        public required List<ReviewDecisionDto> Decisions { get; init; }
    }
}
