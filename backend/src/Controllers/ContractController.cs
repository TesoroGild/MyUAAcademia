using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ContractController : ControllerBase
    {
        public readonly IContractInterface _contractInterface;
        private readonly IMapper _mapper;

        public ContractController(IContractInterface contractInterface, IMapper mapper)
        {
            _contractInterface = contractInterface;
            _mapper = mapper;
        }


        //CREATE
        [HttpPost("")]
        [ProducesResponseType(200, Type = typeof(Contracts))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult CreateContract([FromBody] ContractTCDto contractToCreate)
        {
            if (contractToCreate == null) return BadRequest(ModelState);

            var roleError = CheckGrantedRole(contractToCreate.GrantedRole);
            if (roleError != null)
                return BadRequest(new { success = false, message = roleError });

            string codeEmp = contractToCreate.TypeOfEmployment == EmploymentType.FullTime ? "1" : "2";

            string codeOffer = contractToCreate.TypeOfOffer switch
            {
                OfferType.Permanent => "1",
                OfferType.Temporary => "2",
                OfferType.Seasonal => "3",
                OfferType.Replacement => "4",
                OfferType.Internship => "5",
                OfferType.FixedTerm => "6",
                _ => "0"
            };

            string codeDept = contractToCreate.Department switch
            {
                "Danse" => "01",
                "Chimie" => "02",
                "Communication sociale et publique" => "03",
                "Éducation et pédagogie" => "04",
                "Enseignement" => "05",
                "Finance" => "06",
                "Géographie" => "07",
                "Histoire" => "08",
                "Informatique" => "09",
                "Mathématiques" => "10",
                "Psychologie" => "11",
                "Relations humaines" => "12",
                "Science politique" => "13",
                _ => "00"
            };

            string codeFac = contractToCreate.Faculty switch
            {
                "Arts" => "1",
                "Communication" => "2",
                "Science politique et droit" => "3",
                "Sciences" => "4",
                "Sciences de l’éducation" => "5",
                "Sciences de la gestion" => "6",
                "Sciences humaines" => "7",
                _ => "0"
            };

            var prefix = codeEmp + codeOffer + codeDept + codeFac;
            var sequence = _contractInterface.NextContractSequence(prefix);
            if (sequence == null)
                return Conflict(new { success = false, message = "Plus aucun numéro disponible pour ce type de poste." });

            contractToCreate.Code = prefix + sequence.Value.ToString("D3");
            var contractMap = _mapper.Map<Contracts>(contractToCreate);

            Contracts? contractCreated;
            try
            {
                contractCreated = _contractInterface.CreateContract(contractMap);
            }
            catch (DbUpdateException)
            {
                return Conflict(new { success = false, message = "Un poste vient d'être créé avec le même numéro. Réessayez." });
            }

            if (contractCreated == null)
            {
                ModelState.AddModelError("", "Erreur lors de la création du programme.");
                return StatusCode(500, ModelState);
            }

            return Ok(contractCreated);
        }


        // Rôles qu'un poste peut donner. Pas Admin (compte institutionnel, exempté de contrat), pas Student.
        public static readonly UserRole[] GrantableRoles = [UserRole.Professor, UserRole.Director, UserRole.Secretary, UserRole.Cashier];

        private static string? CheckGrantedRole(UserRole? role) => role switch
        {
            null => "Le rôle donné par le poste est obligatoire.",
            var r when !GrantableRoles.Contains(r.Value) => "Ce rôle ne peut pas être donné par un poste (Professor, Director, Secretary ou Cashier).",
            _ => null
        };

        //READ
        [HttpGet("")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<Contracts>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}")]
        public IActionResult GetContracts()
        {
            var contracts = _contractInterface.GetContracts();


            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(contracts);
        }

        //READ
        [HttpGet("{code}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<Contracts>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}, {nameof(UserRole.Director)}")]
        public IActionResult GetContract(string code)
        {
            return Ok();
        }


        //UPDATE

        //DELETE
    }
}
