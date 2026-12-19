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
        [ProducesResponseType(200, Type = typeof(ClasseDto))]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        [Authorize(Policy = "NotDemo")]
        // newClasseName, facultatif, renomme la salle : ses séances la suivent
        public async Task<IActionResult> UpdateClasse([FromBody] ClasseUpdateDto classeToUpdate, string? newClasseName = null)
        {
            if (!_classeInterface.ClasseExists(classeToUpdate.ClasseName))
                return this.NotFoundError("Salle introuvable.");

            if (classeToUpdate.Capacity is <= 0)
                return this.BadRequestError("La capacité doit être supérieure à 0.");

            var renaming = !string.IsNullOrWhiteSpace(newClasseName) && newClasseName != classeToUpdate.ClasseName;
            if (renaming && _classeInterface.ClasseExists(newClasseName!))
                return this.ConflictError("Une salle porte déjà ce nom.");

            var classe = await _classeInterface.UpdateClasse(classeToUpdate.ClasseName, newClasseName,
                classeToUpdate.Capacity, classeToUpdate.TypeOfClasse);

            return Ok(_mapper.Map<ClasseDto>(classe));
        }
    }
}
