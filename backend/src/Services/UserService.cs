using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using System.Text;

namespace MyUAAcademiaB.Services
{
    public class UserService : IUserService
    {

        public string GenerateEmail(string firstName, string lastName)
        {
            var email = new StringBuilder();
            var fistNameNoSpace = firstName.Replace(" ", "_");

            email.Append(fistNameNoSpace.ToLower());
            email.Append(".");
            email.Append(lastName.ToLower());
            email.Append("@myua.ca");

            return email.ToString();
        }

        public string GeneratePermanentCode(string lastName, string firstName, DateOnly birthDay, char sexe, Random rnd = null)
        {
            var codePermanent = new StringBuilder();
            codePermanent.Append(lastName.Substring(0, 3).ToUpper());
            codePermanent.Append(firstName.Substring(0, 1).ToUpper());

            int day = birthDay.Day;
            int month = birthDay.Month;
            int year = birthDay.Year;

            if (year >= 2000) day += 62;

            if (sexe.Equals('F')) month += 50;
            else if (sexe.Equals('M')) month += 25;
            else if (sexe.Equals('O')) month += 10;
            else if (sexe.Equals('-')) month += 75;

            codePermanent.Append(day.ToString("D2"));
            codePermanent.Append(month.ToString("D2"));
            codePermanent.Append(year.ToString("D4"));

            rnd ??= new Random();
            codePermanent.Append(rnd.Next(10, 99));

            return codePermanent.ToString();
        }

        public string SetFirstPasssword(string lastName, string firstName)
        {
            var firstPwd = new StringBuilder();
            firstPwd.Append(lastName.Substring(0, 3).ToUpper());
            firstPwd.Append("helloyou");
            firstPwd.Append(firstName.Substring(0, 2).ToUpper());
            return firstPwd.ToString();
        }

        public List<UserTDDto> AttachDossierInfo(
            List<UserTDDto> students,
            IReadOnlyDictionary<string, ApplicationCountsDto> countsByStudent,
            DossierStatus? filter)
        {
            foreach (var s in students)
            {
                s.Counts = countsByStudent.TryGetValue(s.PermanentCode, out var c) ? c : new ApplicationCountsDto();
                s.DossierStatus = DossierStatusCalculator.Compute(s.Counts);
            }

            return students
                .Where(s => filter is null || s.DossierStatus == filter)
                .OrderBy(s => Rank(s.DossierStatus))
                .ThenBy(s => s.Counts!.FirstAppliedAt ?? DateTime.MaxValue)
                .ThenBy(s => s.LastName)
                .ToList();
        }

        private static int Rank(DossierStatus? s) => s switch
        {
            DossierStatus.ToProcess => 0,
            DossierStatus.Admitted => 1,
            DossierStatus.Refused => 2,
            DossierStatus.None => 3,
            _ => 3
        };
    }
}
