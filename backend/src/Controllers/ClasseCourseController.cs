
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
        private readonly IEmployeeInterface _employeeInterface;

        public ClasseCourseController(IClasseCourseInterface classeCourseInterface,
            IClasseCourseService classeCourseService, IUserProgramInterface userProgramInterface,
            IEmployeeInterface employeeInterface, IMapper mapper)
        {
            _employeeInterface = employeeInterface;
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
            // Sans professeur : null (une chaîne vide violerait la clé étrangère vers les employés)
            if (string.IsNullOrWhiteSpace(classeCourseToCreate.TaughtBy))
                classeCourseToCreate.TaughtBy = null;
            else if (!_employeeInterface.EmployeeExists(classeCourseToCreate.TaughtBy))
                return this.NotFoundError("Professeur introuvable.");

            var classeCourseToCreateMap = _mapper.Map<ClassesCourses>(classeCourseToCreate);
            // Une panne de base remonte au gestionnaire global (500)
            var newSchedule = _classeCourseInterface.ScheduleACourse(classeCourseToCreateMap);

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

            var actor = new RegistrationActor(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", User.IsStaff());
            var r = _classeCourseService.CopySession(actor, dto);

            return r.Result.Outcome switch
            {
                ReviewOutcome.Ok => Ok(new { success = true, copied = r.Copied, withoutProfessor = r.WithoutProfessor, skipped = r.Skipped }),
                _ => this.FromFailure(r.Result)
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
                return this.FromFailure(r.Result);

            return Ok(_mapper.Map<List<ClasseCourseDto>>(r.Courses));
        }

        [HttpGet("classe-course")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCourseDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        public IActionResult GetClasseCourse()
        {
            var classesCourses = _mapper.Map<List<ClasseCourseDto>>(_classeCourseInterface.GetClasseCourse());

            return Ok(classesCourses);
        }

        [HttpGet("classe-course/{title}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCourseDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        public IActionResult GetClasseCourseByProgram(string title)
        {
            var classesCourses = _mapper.Map<List<ClasseCourseDto>>(_classeCourseInterface.GetClasseCoursesByProgram(title));

            return Ok(classesCourses);
        }

        [HttpPost("student-session-courses")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCourseDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}, {nameof(UserRole.Student)}")]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetStudentSessionCourse(UserSessionInfos userSessionInfos)
        {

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
            if (!this.IsOwnerOrStaff(permanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");

            var actor = new RegistrationActor(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", User.IsStaff());
            var available = _classeCourseService.GetAvailableCourses(actor, permanentCode, session);

            return available.Result.Outcome switch
            {
                ReviewOutcome.Ok => Ok(available.Courses),
                _ => this.FromFailure(available.Result)
            };
        }

        [HttpGet("professor-courses/{profCode}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseCoursesProgramDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        public async Task<IActionResult> GetProfessorCoursesAsync(string profCode)
        {
            if (User.IsProfessorAccessingOther(profCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres séances.");

            var professorCourses = await _classeCourseInterface.GetProfessorCourses(profCode);

            return Ok(professorCourses);
        }


        /*UPDATE*/
        [HttpPut("assign-prof-course")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}")]
        [Authorize(Policy = "NotDemo")]
        public async Task<IActionResult> AssignProfToClasseCourse([FromBody] ProfCCoursesIdDto profCourseIds)
        {
            if (!_classeCourseInterface.IsClasseExist(profCourseIds.ClassCourseId + ""))
                return this.NotFoundError("Séance introuvable.");

            // Avant : un code de professeur inconnu faisait échouer l'écriture en base (500)
            if (!_employeeInterface.EmployeeExists(profCourseIds.ProfessorCode))
                return this.NotFoundError("Professeur introuvable.");

            // 0 ligne modifiée quand le même professeur est réassigné : ce n'est pas une erreur (c'était un 500)
            await _classeCourseInterface.AddProfessor(profCourseIds);

            return this.Done("Professeur assigné à la séance.");
        }
    }
}
