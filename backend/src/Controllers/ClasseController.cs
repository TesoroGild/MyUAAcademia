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
    public class ClasseController : ControllerBase
    {
        private readonly IClasseInterface _classeInterface;
        private readonly IMapper _mapper;

        public ClasseController(IClasseInterface classeInterface, IMapper mapper)
        {
            _classeInterface = classeInterface;
            _mapper = mapper;
        }

        /*CREATE*/
        [HttpPost("classes")]
        [ProducesResponseType(200, Type = typeof(Classes))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult CreateClass([FromBody] ClasseDto classeTocreate)
        {
            var classeExist = _classeInterface.ClasseExists(classeTocreate.ClasseName);

            if (classeExist)
                return this.ConflictError("La salle existe déjà.");

            var classeMap = _mapper.Map<Classes>(classeTocreate);
            // Une panne de base remonte au gestionnaire global (500)
            var classeCreated = _classeInterface.CreateClasse(classeMap);

            return Ok(classeCreated);
        }

        /*READ*/
        [HttpGet("classes")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseDto>))]
        public IActionResult GetClasses()
        {
            var classes = _classeInterface.GetClasses();
            var classesMap = _mapper.Map<List<ClasseDto>>(classes);

            return Ok(classesMap);
        }

        /*UPDATE*/
        [HttpPut("classes")]
        [ProducesResponseType(200, Type = typeof(Classes))]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult UpdateClasse([FromBody] ClasseDto classeToUpdate, string newClasseName)
        {
            if (!_classeInterface.ClasseExists(classeToUpdate.ClasseName))
                return this.NotFoundError("Salle introuvable.");

            classeToUpdate.ClasseName = newClasseName;
            var classeMap = _mapper.Map<Classes>(classeToUpdate);
            var classe = _classeInterface.UpdateClasse(classeMap);

            return Ok(classe);
        }
    }
}
