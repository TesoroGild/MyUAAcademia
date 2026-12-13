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
            if (classeTocreate == null) return BadRequest(ModelState);

            var classeExist = _classeInterface.ClasseExists(classeTocreate.ClasseName);

            if (classeExist)
            {
                ModelState.AddModelError("", "La salle existe déjà.");
                return StatusCode(422, ModelState);
            }

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var classeMap = _mapper.Map<Classes>(classeTocreate);
            var classeCreated = _classeInterface.CreateClasse(classeMap);

            if (classeCreated == null)
            {
                ModelState.AddModelError("", "Erreur lors de l'ajout d'une salle.");
                return StatusCode(500, ModelState);
            }

            return Ok(classeCreated);
        }

        /*READ*/
        [HttpGet("classes")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClasseDto>))]
        public IActionResult GetClasses()
        {
            var classes = _classeInterface.GetClasses();
            var classesMap = _mapper.Map<List<ClasseDto>>(classes);

            if (!ModelState.IsValid) return BadRequest(ModelState);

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
            if (classeToUpdate == null) return BadRequest(ModelState);

            if (!_classeInterface.ClasseExists(classeToUpdate.ClasseName))
            {
                ModelState.AddModelError("", "La classe n'existe pas.");
                return StatusCode(400, ModelState);
            }

            classeToUpdate.ClasseName = newClasseName;
            var classeMap = _mapper.Map<Classes>(classeToUpdate);
            var classe = _classeInterface.UpdateClasse(classeMap);

            if (classe == null)
            {
                ModelState.AddModelError("", "Erreur lors de la mise à jour de la classe.");
                return StatusCode(500, ModelState);
            }

            return Ok(classe);
        }
    }
}
