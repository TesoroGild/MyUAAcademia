using AutoMapper;
using Microsoft.AspNetCore.Identity;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Services
{
    public class BillService : IBillService
    {
        private readonly IUserInterface _userInterface;
        private readonly IBillInterface _billInterface;
        private readonly IClasseCourseInterface _classeCourseInterface;
        private readonly IMapper _mapper;

        public BillService(IUserInterface userInterface, IBillInterface billInterface, IClasseCourseInterface classeCourseInterface,
            IMapper mapper)
        {
            _userInterface = userInterface;
            _billInterface = billInterface;
            _classeCourseInterface = classeCourseInterface;
            _mapper = mapper;
        }
        public double CalculateAmount(IEnumerable<Courses> courses)
        {
            if (courses == null || !courses.Any())
            {
                return 0;
            }

            return courses.Sum(c => c.Price);
        }

        public double CalculateAmount(IEnumerable<BillCoursePrice> coursesAPrices)
        {
            if (coursesAPrices == null || !coursesAPrices.Any())
            {
                return 0;
            }

            return coursesAPrices.Sum(c => c.Price);
        }
    }
}
