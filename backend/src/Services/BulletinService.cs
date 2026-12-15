using AutoMapper;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Services
{
    public class BulletinService : IBulletinService
    {
        private readonly IBulletinInterface _bulletinInterface;
        private readonly IMapper _mapper;
        private readonly IUserCourseInterface _userCourseInterface;
        private readonly IClasseCourseInterface _classeCourseInterface;
        private readonly ICourseInterface _courseInterface;
        private readonly ISchoolReportService _schoolReportService;
        //private readonly _;

        public BulletinService(IBulletinInterface bulletinInterface, IMapper mapper, IUserCourseInterface userCourseInterface,
            IClasseCourseInterface classeCourseInterface, ICourseInterface courseInterface, ISchoolReportService schoolReportService)
        {
            _bulletinInterface = bulletinInterface;
            _mapper = mapper;
            _userCourseInterface = userCourseInterface;
            _classeCourseInterface = classeCourseInterface;
            _courseInterface = courseInterface;
            _schoolReportService = schoolReportService;
        }

        public double CalculateAverage(IEnumerable<Bulletins> bullettins)
        {
            if (bullettins == null || !bullettins.Any())
            {
                return 0.0;
            }

            var grades = bullettins.Select(b => b.Grade).Where(b => b.HasValue);
            return (double)(grades.Any() ? grades.Average() : 0.0);

        }

        public Mention SetMention(double grade) => MentionFor(grade);

        public static Mention MentionFor(double grade)
        {
            if (grade >= 95) return Mention.APlus;
            if (grade >= 90) return Mention.A;
            if (grade >= 85) return Mention.AMinus;
            if (grade >= 82) return Mention.BPlus;
            if (grade >= 78) return Mention.B;
            if (grade >= 75) return Mention.BMinus;
            if (grade >= 72) return Mention.CPlus;
            if (grade >= 68) return Mention.C;
            if (grade >= 65) return Mention.CMinus;
            if (grade >= 62) return Mention.DPlus;
            if (grade >= 60) return Mention.D;
            if (grade >= 50) return Mention.DMinus;
            return Mention.E;
        }
    }
}
