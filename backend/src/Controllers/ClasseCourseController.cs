
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Security.Claims;

namespace MyUAAcademiaB.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClasseCourseController : ControllerBase
    {
        private readonly IClasseCourseInterface _classeCourseInterface;
        private readonly IClasseCourseService _classeCourseService;
        private readonly IMapper _mapper;
        private readonly IUserProgramInterface _userProgramInterface;

        public ClasseCourseController(IClasseCourseInterface classeCourseInterface,
            IClasseCourseService classeCourseService, IUserProgramInterface userProgramInterface,
            IMapper mapper)
        {
            _classeCourseInterface = classeCourseInterface;
            _userProgramInterface = userProgramInterface;
            _classeCourseService = classeCourseService;
            _mapper = mapper;
        }

        /*CREATE*/
        [HttpPost("classe-course")]
        [ProducesResponseType(200, Type = typeof(ClassesCourses))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult ScheduleACourse(ClasseCourseDto classeCourseToCreate)
        {
            if (classeCourseToCreate == null) return BadRequest(ModelState);

            var classeCourseToCreateMap = _mapper.Map<ClassesCourses>(classeCourseToCreate);
            var newSchedule = _classeCourseInterface.ScheduleACourse(classeCourseToCreateMap);

            if (newSchedule == null)
            {
                ModelState.AddModelError("", "Erreur lors de la création d'un cours dans une salle.");
                return StatusCode(500, ModelState);
            }

            return Ok(newSchedule);
        }

        [HttpPost("copy-session")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult CopySession([FromBody] CopySessionDto dto)
        {
            if (dto == null) return BadRequest(ModelState);

            var actor = new RegistrationActor(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", User.IsStaff());
            var r = _classeCourseService.CopySession(actor, dto);

            return r.Result.Outcome switch
            {
                ReviewOutcome.Ok => Ok(new { success = true, copied = r.Copied, withoutProfessor = r.WithoutProfessor, skipped = r.Skipped }),
                ReviewOutcome.BadRequest => BadRequest(new { success = false, code = r.Result.Code, message = r.Result.Message }),
                ReviewOutcome.NotFound => NotFound(new { success = false, code = r.Result.Code, message = r.Result.Message }),
                ReviewOutcome.Conflict => Conflict(new { success = false, code = r.Result.Code, message = r.Result.Message }),
                _ => StatusCode(500)
            };
        }

        /*READ*/
        [HttpPost("classes-courses-by-program-session")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCourseDto>))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetClasseCourseByProgramSession([FromBody] ProgramSessionDto programSession)
        {
            var r = _classeCourseService.GetProgramSessionClassesCourses(programSession);
            if (r.Result.Outcome != ReviewOutcome.Ok)
                return BadRequest(new { success = false, code = r.Result.Code, message = r.Result.Message });

            return Ok(_mapper.Map<List<ClasseCourseDto>>(r.Courses));
        }

        [HttpGet("classe-course")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCourseDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        public IActionResult GetClasseCourse()
        {
            var classesCourses = _mapper.Map<List<ClasseCourseDto>>(_classeCourseInterface.GetClasseCourse());

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(classesCourses);
        }

        [HttpGet("classe-course/{title}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCourseDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        public IActionResult GetClasseCourseByProgram(string title)
        {
            var classesCourses = _mapper.Map<List<ClasseCourseDto>>(_classeCourseInterface.GetClasseCoursesByProgram(title));

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(classesCourses);
        }

        [HttpPost("student-courses-by-ids")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCourses1>))]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetClasseCourseById(ICollection<int> courseIds)
        {
            if (courseIds.Count == 0) return BadRequest(ModelState);
            var studentClassesCourses = _classeCourseInterface.GetClasseCourseById(courseIds);
            return Ok(studentClassesCourses);
        }

        [HttpPost("student-session-courses")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCourseDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}, {nameof(UserRole.Student)}")]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetStudentSessionCourse(UserSessionInfos userSessionInfos)
        {
            if (userSessionInfos == null) return BadRequest(ModelState);

            if (!this.IsOwnerOrStaff(userSessionInfos.PermanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");
            var studentClassesCourses = _classeCourseInterface.GetStudentSessionCourse(userSessionInfos);
            var classesCoursesMap = _mapper.Map<List<ClasseCourseDto>>(studentClassesCourses);
            return Ok(classesCoursesMap);
        }

        [HttpPost("courses/sessions/{permanentCode}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCoursesName>))]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        [ProducesResponseType(409)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Student)}")]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetClasseCourseBySessions([FromBody] SessionKeyDto session, string permanentCode)
        {
            if (session == null) return BadRequest(ModelState);
            if (!this.IsOwnerOrStaff(permanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");

            var actor = new RegistrationActor(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", User.IsStaff());
            var available = _classeCourseService.GetAvailableCourses(actor, permanentCode, session);

            return available.Result.Outcome switch
            {
                ReviewOutcome.Ok => Ok(available.Courses),
                ReviewOutcome.BadRequest => BadRequest(new { success = false, code = available.Result.Code, message = available.Result.Message }),
                ReviewOutcome.Conflict => Conflict(new { success = false, code = available.Result.Code, message = available.Result.Message }),
                _ => StatusCode(500)
            };
        }

        [HttpGet("professor-courses/{profCode}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCoursesProgramDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        public async Task<IActionResult> GetProfessorCoursesAsync(string profCode)
        {
            var professorCourses = await _classeCourseInterface.GetProfessorCourses(profCode);

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(professorCourses);
        }


        /*UPDATE*/
        [HttpPut("add-remove-student")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClassesCourses>))]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        [Authorize(Policy = "NotDemo")]   // malgré son nom, réécrit toute la séance : c'est du catalogue
        public IActionResult UpdateACourse([FromBody] ClasseCourseDto classesCourses)
        {
            if (classesCourses == null) return BadRequest(ModelState);

            var classeCourseMap = _mapper.Map<ClassesCourses>(classesCourses);
            var newSchedule = _classeCourseInterface.UpdateACourse(classeCourseMap);

            if (newSchedule == null)
            {
                ModelState.AddModelError("", "Erreur lors de l'inscription de l'étudiant.");
                return StatusCode(500, ModelState);
            }

            return Ok(newSchedule);
        }

        [HttpPut("assign-prof-course")]
        [ProducesResponseType(200, Type = typeof(bool))]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}")]
        [Authorize(Policy = "NotDemo")]
        public async Task<IActionResult> AssignProfToClasseCourse([FromBody] ProfCCoursesIdDto profCourseIds)
        {
            if (profCourseIds == null) return BadRequest(ModelState);

            var courseExist = _classeCourseInterface.IsClasseExist(profCourseIds.ClassCourseId + "");

            if (!courseExist)
            {
                return StatusCode(400, new { message = "Le prof ou le cours n'existe pas" });
            }

            var rslt = await _classeCourseInterface.AddProfessor(profCourseIds);

            if (rslt <= 0)
            {
                ModelState.AddModelError("", "Erreur lors de l'assignation du professeur.");
                return StatusCode(500, ModelState);
            }

            return Ok(true);
        }
    }
}
