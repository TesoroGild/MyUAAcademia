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
    public class UserProgramController : ControllerBase
    {
        private readonly IUserProgramInterface _userProgramInterface;
        private readonly IUserProgramService _userProgramService;
        private readonly IMapper _mapper;
        private readonly IUserInterface _userInterface;

        public UserProgramController(
            IUserProgramInterface userProgramInterface, IMapper mapper,
            IUserProgramService userProgramService,
            IUserInterface userInterface)
        {
            _userProgramInterface = userProgramInterface;
            _userProgramService = userProgramService;
            _mapper = mapper;
            _userInterface = userInterface;
        }

        private IActionResult ToResponse(ReviewResult result, string permanentCode, string okMessage,
            bool includePrograms = true) =>
            result.Outcome switch
            {
                ReviewOutcome.Ok when includePrograms =>
                    Ok(new { success = true, message = okMessage, programs = _userProgramService.BuildStudentPrograms(permanentCode) }),
                ReviewOutcome.Ok =>
                    Ok(new { success = true, message = okMessage }),
                ReviewOutcome.BadRequest => BadRequest(new { success = false, message = result.Message }),
                ReviewOutcome.NotFound => NotFound(new { success = false, message = result.Message }),
                ReviewOutcome.Conflict => Conflict(new { success = false, message = result.Message }),
                _ => StatusCode(500)
            };


        /*CREATE*/
        [HttpPost("applications/review")]
        [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Director)},{nameof(UserRole.Secretary)}")]
        public IActionResult Review([FromBody] ReviewApplicationsDto dto)
        {
            if (User.HasClaim("isDemo", "true") && !_userProgramInterface.IsDemoStudent(dto.PermanentCode))
                return this.Forbidden(ForbiddenCodes.DemoAccount, "Un compte de démonstration ne peut traiter que les dossiers de démonstration.");

            var adminCode = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (adminCode == null) return Unauthorized();

            return ToResponse(_userProgramService.Review(adminCode, dto), dto.PermanentCode, "Décisions enregistrées.");
        }

        [HttpPost("applications/respond")]
        [Authorize(Roles = nameof(UserRole.Student))]
        [Authorize(Policy = "NotDemo")]
        public IActionResult Respond([FromBody] RespondApplicationsDto dto)
        {
            var code = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (code == null) return Unauthorized();

            return ToResponse(_userProgramService.Respond(code, dto), code, "Réponses enregistrées.", includePrograms: false);
        }

        [HttpPost("applications/apply")]
        [Authorize(Roles = nameof(UserRole.Student))]
        [Authorize(Policy = "NotDemo")]
        public IActionResult Apply([FromBody] ApplyDto dto)
        {
            var code = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (code == null) return Unauthorized();

            return ToResponse(_userProgramService.Apply(code, null, dto.Titles), code,
                "Candidatures enregistrées.", includePrograms: false);
        }

        [HttpPost("applications/create-for-student")]
        [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Director)},{nameof(UserRole.Secretary)}")]
        public IActionResult CreateForStudent([FromBody] CreateForStudentDto dto)
        {
            var staffCode = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (staffCode == null) return Unauthorized();

            if (User.HasClaim("isDemo", "true") && !_userProgramInterface.IsDemoStudent(dto.PermanentCode))
                return this.Forbidden(ForbiddenCodes.DemoAccount,
                    "Un compte de démonstration ne peut traiter que les dossiers de démonstration.");

            if (_userInterface.GetUser(dto.PermanentCode) == null)
                return NotFound(new { success = false, message = "Étudiant introuvable." });

            return ToResponse(_userProgramService.Apply(dto.PermanentCode, staffCode, dto.Titles),
                dto.PermanentCode, "Candidatures enregistrées.", includePrograms: false);
        }


        /*READ*/
        [HttpGet("students-in-the-program/{progTitle}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<UserV3Dto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Director)},{nameof(UserRole.Professor)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetStudentsInTheProgram(string progTitle)
        {
            var studentsInProgram = _userProgramInterface.GetStudentsInTheProgram(progTitle);
            var students = _mapper.Map<List<UserV3Dto>>(_userInterface.GetStudents());

            //var studentsNotInProgram = studentsInProgram.Where(sip => !students.Any(s => s.PermanentCode == sip.PermanentCode)).ToList();
            var studentsInTheProgram = students.Where(s => studentsInProgram.Contains(s.PermanentCode)).ToList();


            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(studentsInTheProgram);
        }

        [HttpGet("applications/me")]
        [Authorize(Roles = nameof(UserRole.Student))]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public IActionResult GetMyApplications()
        {
            var code = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (code == null) return Unauthorized();

            var programs = _userProgramService.BuildStudentPrograms(code)
                .OrderBy(p => p.AppliedAt)
                .ToList();

            return Ok(new { success = true, programs });
        }


        /*UPDATE*/


        /*DELETE*/
    }
}
