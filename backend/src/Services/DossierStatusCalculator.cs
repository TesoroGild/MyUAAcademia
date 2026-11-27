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
            return DossierStatus.Admitted;      // aucune Pending et au moins une non refusée
        }
    }
}
