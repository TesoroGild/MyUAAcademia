using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CourseController : ControllerBase
    {
        private readonly ICourseInterface _courseInterface;
        private readonly IMapper _mapper;

        public CourseController(ICourseInterface courseInterface, IMapper mapper)
        {
            _courseInterface = courseInterface;
            _mapper = mapper;
        }

        /*CREATE*/
        [HttpPost("courses")]
        [ProducesResponseType(200, Type = typeof(Courses))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult CreateCourse([FromBody] CourseDto courseTocreate)
        {
            if (_courseInterface.CourseExists(courseTocreate.Sigle))
                return this.ConflictError("Le cours existe déjà.");

            var courseMap = _mapper.Map<Courses>(courseTocreate);
            // Une panne de base remonte au gestionnaire global (500)
            var courseCreated = _courseInterface.CreateCourse(courseMap);

            return Ok(courseCreated);
        }

        /*READ*/
        [HttpGet("courses")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<CourseDto>))]
        public IActionResult GetCourses()
        {
            var courses = _mapper.Map<List<CourseDto>>(_courseInterface.GetCourses());

            return Ok(courses);
        }

        [HttpPost("courses/program")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<CourseDto>))]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetProgramCourses([FromBody] ProgramSelectionDto programsTitlesJson)
        {
            var programsTitles = programsTitlesJson.ProgramsTitles;
            if (programsTitles == null || programsTitles.Count == 0) return this.BadRequestError("Choisissez au moins un programme.");

            var courses = _mapper.Map<List<CourseDto>>(_courseInterface.GetProgramCoursesByProgram(programsTitles));

            return Ok(courses);
        }

        [HttpPost("student-session-courses")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<CoursePriceDto>))]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetSessionCoursePrice(UserSessionInfos userSessionInfos)
        {
            var studentClassesCourses = _courseInterface.GetSessionCoursePrice(userSessionInfos);
            var classesCoursesMap = _mapper.Map<List<CoursePriceDto>>(studentClassesCourses);
            return Ok(classesCoursesMap);
        }

    }
}
