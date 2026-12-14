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
    public class ProgramController : ControllerBase
    {
        private readonly IProgramInterface _programInterface;
        private readonly IMapper _mapper;
        private readonly IUserProgramService _userProgramService;
        private readonly IUserInterface _userInterface;

        public ProgramController(IProgramInterface programInterface, IMapper mapper, IUserProgramService userProgramService,
            IUserInterface userInterface)
        {
            _programInterface = programInterface;
            _mapper = mapper;
            _userProgramService = userProgramService;
            _userInterface = userInterface;
        }

        /*CREATE*/
        [HttpPost("program")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<Programs>))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult CreateProgram([FromBody] ProgramDto programTocreate)
        {
            var titleExist = _programInterface.ProgramExist(programTocreate.Title);

            if (titleExist)
                return this.ConflictError("Le programme existe déjà.");

            var programMap = _mapper.Map<Programs>(programTocreate);
            // Une panne de base remonte au gestionnaire global (500)
            var programCreated = _programInterface.CreateProgram(programMap);

            return Ok(programCreated);
        }

        /*READ*/
        [HttpGet("{permanentcode}")]
        [ProducesResponseType(200)]
        [ProducesResponseType(403)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}, {nameof(UserRole.Student)}, {nameof(UserRole.Cashier)}")]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetStudentPrograms(string permanentCode)
        {
            if (!this.IsOwnerOrStaff(permanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");
            if (User.IsStudentAccessingOther(permanentCode)) return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");
            if (!_userInterface.StudentExists(permanentCode)) return this.NotFoundError("Étudiant introuvable.");

            return Ok(_userProgramService.BuildStudentPrograms(permanentCode));
        }

        [HttpGet("programs")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ProgramDto>))]
        public IActionResult GetPrograms()
        {
            var programs = _programInterface.GetPrograms();
            var programsMap = _mapper.Map<List<ProgramDto>>(programs);

            return Ok(programsMap);
        }

        [HttpGet("programs/{grade}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ProgramDto>))]
        public IActionResult GetProgramsByGrade(Grade grade)
        {
            var programs = _programInterface.GetProgramsByGrade(grade);
            var programsMap = _mapper.Map<List<ProgramDto>>(programs);

            return Ok(programsMap);
        }


        /*UPDATE*/



        /*DELETE*/
    }
}
