using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;

namespace MyUAAcademiaB.Services
{
    public static class DossierStatusCalculator
    {
        public static DossierStatus Compute(ApplicationCountsDto c)
        {
            if (c.Total == 0) return DossierStatus.None;
            if (c.Pending > 0) return DossierStatus.ToProcess;
            if (c.Refused == c.Total) return DossierStatus.Refused;
            return DossierStatus.Admitted;
        }

        public static StudentPhase ComputePhase(ApplicationCountsDto c)
        {
            if (c.Total == 0) return StudentPhase.None;
            if (c.Enrolled > 0) return StudentPhase.Active;
            if (c.Accepted > 0) return StudentPhase.Choosing;
            if (c.Pending > 0) return StudentPhase.Waiting;
            return StudentPhase.Refused;     // tout est Refused ou Declined
        }

        public static bool HasPendingResponse(ApplicationCountsDto c) => c.Accepted > 0;
    }
}
