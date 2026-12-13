using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Dto;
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
            if (courseTocreate == null) return BadRequest(ModelState);

            var studentExist = _courseInterface.CourseExists(courseTocreate.Sigle);

            if (studentExist)
            {
                ModelState.AddModelError("", "Le cours existe déjà.");
                return StatusCode(422, ModelState);
            }

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var courseMap = _mapper.Map<Courses>(courseTocreate);
            var courseCreated = _courseInterface.CreateCourse(courseMap);

            if (courseCreated == null)
            {
                ModelState.AddModelError("", "Erreur lors de la création du cours.");
                return StatusCode(500, ModelState);
            }

            return Ok(courseCreated);
        }

        /*READ*/
        [HttpGet("courses")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<CourseDto>))]
        public IActionResult GetCourses()
        {
            var courses = _mapper.Map<List<CourseDto>>(_courseInterface.GetCourses());

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(courses);
        }

        [HttpPost("courses/program")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<CourseDto>))]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetProgramCourses([FromBody] ProgramSelectionDto programsTitlesJson)
        {
            var programsTitles = programsTitlesJson.ProgramsTitles;
            if (programsTitles == null || programsTitles.Count == 0) return BadRequest(ModelState);

            var courses = _mapper.Map<List<CourseDto>>(_courseInterface.GetProgramCoursesByProgram(programsTitles));

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(courses);
        }

        [HttpPost("student-session-courses")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<CoursePriceDto>))]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetSessionCoursePrice(UserSessionInfos userSessionInfos)
        {
            if (userSessionInfos == null) return BadRequest(ModelState);
            var studentClassesCourses = _courseInterface.GetSessionCoursePrice(userSessionInfos);
            var classesCoursesMap = _mapper.Map<List<CoursePriceDto>>(studentClassesCourses);
            return Ok(classesCoursesMap);
        }

    }
}
