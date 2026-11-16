using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IBulletinService
    {
        //decimal
        double CalculateAverage(IEnumerable<Bulletins> bullettins);
        Mention SetMention(double grade);
    }
}
