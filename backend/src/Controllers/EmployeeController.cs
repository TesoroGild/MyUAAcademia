using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Globalization;
using System.Security.Claims;

namespace MyUAAcademiaB.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmployeeController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IEmployeeInterface _employeeInterface;
        private readonly IEmployeeService _employeeService;
        private readonly IMapper _mapper;
        private readonly IUserService _userService;
        private readonly IUserInterface _userInterface;
        private readonly ISessionCalendar _sessionCalendar;   // « aujourd'hui » en heure de Toronto
        private readonly IContractInterface _contractInterface;

        public EmployeeController(IAuthService authService, IEmployeeInterface employeeInterface,
            IEmployeeService employeeService, IUserService userService, IMapper mapper,
            IUserInterface userInterface, ISessionCalendar sessionCalendar, IContractInterface contractInterface)
        {
            _contractInterface = contractInterface;
            _userInterface = userInterface;
            _sessionCalendar = sessionCalendar;
            _authService = authService;
            _employeeInterface = employeeInterface;
            _employeeService = employeeService;
            _mapper = mapper;
            _userService = userService;
        }

        /*CREATE*/
        [HttpPost("employee")]
        [ProducesResponseType(200, Type = typeof(string))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult CreateEmployee([FromBody] EmployeeTCDto employeeTocreate)
        {
            if (employeeTocreate == null) return BadRequest(ModelState);

            DateOnly parseBirthDay;

            if (!DateOnly.TryParseExact(employeeTocreate.BirthDay, "yyyy-MM-dd",
                           CultureInfo.InvariantCulture,
                           DateTimeStyles.None,
                           out parseBirthDay))
                return BadRequest(new { success = false, message = "Date de naissance invalide (format aaaa-mm-jj)." });

            var birthError = ProfileRules.CheckBirthDay(parseBirthDay, _sessionCalendar.Today(), ProfileRules.EmployeeMinAge);
            if (birthError != null)
                return BadRequest(new { success = false, message = birthError });

            // Le rôle vient du poste (Contracts.GrantedRole) ; l'intitulé est un texte libre
            var contract = _contractInterface.GetContract(employeeTocreate.ContractCode);
            if (contract == null)
                return NotFound(new { success = false, message = "Poste introuvable." });
            var role = contract.GrantedRole;

            // Vérifiées avant toute écriture : sinon l'employé existerait sans contrat
            var dateError = EmploymentRules.CheckDates(employeeTocreate.RealStartingDate, employeeTocreate.RealEndDate);
            if (dateError != null)
                return BadRequest(new { success = false, message = dateError });

            var code = _employeeService.GenerateCode(employeeTocreate.LastName, employeeTocreate.FirstName, parseBirthDay, employeeTocreate.Sexe,
            role, employeeTocreate.RealStartingDate);
            var employeeExist = _employeeInterface.EmployeeExists(code);

            if (employeeExist)
            {
                ModelState.AddModelError("", "L'employé existe déjà.");
                //422?
                return StatusCode(422, ModelState);
            }

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var email = _userService.GenerateUniqueEmail(employeeTocreate.FirstName, employeeTocreate.LastName, _userInterface.ProfessionalEmailExists);

            // Créateur et attributeur = l'appelant (le CreatedByCode du corps est ignoré)
            var callerCode = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var now = DateTime.UtcNow;

            var employeeMap = _mapper.Map<Employees>(employeeTocreate);
            employeeMap.Code = code;   // avant le hachage : le code sert de sel
            var pwd = _userService.SetFirstPasssword(employeeMap.LastName, employeeMap.FirstName);
            employeeMap.Pwd = _authService.HashPassword(employeeMap.Code, pwd);
            employeeMap.ProfessionalEmail = email;
            employeeMap.PersonalEmail = employeeTocreate.Email;
            employeeMap.UserRole = role;
            employeeMap.CreatedByCode = callerCode;
            employeeMap.CreatedAt = now;
            employeeMap.IsSuspended = false;
            var employeeCreated = _employeeInterface.CreateEmployee(employeeMap);
            if (employeeCreated == null)
            {
                ModelState.AddModelError("", "Erreur lors de la création de l'employé.");
                return StatusCode(500, ModelState);
            }

            // Contrat initial : même logique que POST {code}/contracts
            var assigned = _employeeService.AssignContract(employeeCreated, contract, new AssignContractDto
            {
                ContractCode = contract.Code,
                RealStartingDate = employeeTocreate.RealStartingDate,
                RealEndDate = employeeTocreate.RealEndDate,
                RealSalary = employeeTocreate.RealSalary
            }, callerCode);
            if (assigned.Result.Outcome != ReviewOutcome.Ok)
            {
                ModelState.AddModelError("", assigned.Result.Message ?? "Erreur lors de l'attribution du contrat.");
                return StatusCode(500, ModelState);
            }

            return Ok(employeeCreated.Code);
        }


        /*READ*/
        [HttpGet("employees")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<EmployeeTDDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Director)}")]
        public IActionResult GetEmployees()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;
            var claims = identity?.Claims.Select(c => new { c.Type, c.Value });

            var entities = _employeeInterface.GetEmployees().ToList();
            var employees = _mapper.Map<List<EmployeeTDDto>>(entities);

            // Une seule requête pour toutes les attributions (pas une par employé)
            var assignments = (_employeeInterface.GetAssignments(null) ?? []).ToLookup(a => a.EmpCode);
            for (var i = 0; i < entities.Count; i++)
                FillStatus(employees[i], entities[i], assignments[entities[i].Code!]);

            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (!User.IsInRole(nameof(UserRole.Admin)))
                employees.ForEach(e => WithoutPersonalData(e));

            return Ok(employees);
        }

        [HttpGet("employee/{code}")]
        [ProducesResponseType(200, Type = typeof(EmployeeTDDto))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}, {nameof(UserRole.Director)}, {nameof(UserRole.Cashier)}")]
        public IActionResult GetEmployee(string code)
        {
            if (!_employeeInterface.EmployeeExists(code)) return NotFound();

            var entity = _employeeInterface.GetEmployee(code);
            var employee = _mapper.Map<EmployeeTDDto>(entity);
            FillStatus(employee, entity, _employeeInterface.GetAssignments(code) ?? []);

            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (!CanSeePersonalData(code))
                WithoutPersonalData(employee);

            return Ok(employee);
        }

        private bool CanSeePersonalData(string code) =>
            User.IsInRole(nameof(UserRole.Admin))
            || string.Equals(User.FindFirstValue(ClaimTypes.NameIdentifier), code, StringComparison.OrdinalIgnoreCase);

        // En poste, accès : calculés à partir des attributions, « aujourd'hui » en heure de Toronto
        private void FillStatus(EmployeeTDDto dto, Employees employee, IEnumerable<EmployeesContracts> assignments)
        {
            var today = _sessionCalendar.Today();
            dto.IsOnDuty = employee.UserRole == UserRole.Admin || EmploymentRules.IsOnDuty(assignments, today);
            dto.HasAccess = EmploymentRules.HasAccess(employee, assignments, today);
        }

        private static EmployeeTDDto WithoutPersonalData(EmployeeTDDto dto)
        {
            dto.Nationality = null;
            dto.PersonalEmail = null;
            dto.StreetAddress = null;
            return dto;
        }

        // ── Attributions de postes ─────────────────────────────────────────────

        [HttpGet("contracts")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<AssignmentDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetAssignments() => Ok(_employeeService.GetAssignments(null));

        [HttpGet("{code}/contracts")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<AssignmentDto>))]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetEmployeeAssignments(string code)
        {
            if (!_employeeInterface.EmployeeExists(code))
                return NotFound(new { success = false, message = "Employé introuvable." });

            return Ok(_employeeService.GetAssignments(code));
        }

        [HttpPost("{code}/contracts")]
        [ProducesResponseType(201, Type = typeof(AssignmentDto))]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult AssignContract(string code, [FromBody] AssignContractDto dto) =>
            FromAssignment(_employeeService.AssignContract(code, dto, User.FindFirstValue(ClaimTypes.NameIdentifier)!), created: true);

        [HttpPut("{code}/contracts/{contractCode}/end")]
        [ProducesResponseType(200, Type = typeof(AssignmentDto))]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult EndContract(string code, string contractCode, [FromBody] EndContractDto dto) =>
            FromAssignment(_employeeService.EndContract(code, contractCode, dto));

        private IActionResult FromAssignment(AssignmentResult r, bool created = false) => r.Result.Outcome switch
        {
            ReviewOutcome.Ok => created ? StatusCode(201, r.Assignment) : Ok(r.Assignment),
            ReviewOutcome.NotFound => NotFound(new { success = false, message = r.Result.Message }),
            ReviewOutcome.Conflict => Conflict(new { success = false, code = r.Result.Code, message = r.Result.Message }),
            ReviewOutcome.Forbidden => this.Forbidden(r.Result.Code!, r.Result.Message!),
            _ => BadRequest(new { success = false, message = r.Result.Message })
        };

        [HttpPost("exist")]
        [ProducesResponseType(200, Type = typeof(VerifiedUserDto))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}, {nameof(UserRole.Director)}")]
        public IActionResult GetEmployee([FromBody] ExistCredentialsDto credentials)
        {
            if (!_employeeInterface.EmployeeExistsV1(credentials.Code, credentials.Email))
                return BadRequest(new
                {
                    success = false,
                    message = "Aucun compte associé."
                });

            var employee = _employeeInterface.GetEmployee(credentials.Code);

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(new VerifiedUserDto
            {
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                UserRole = employee.UserRole,
                UserCode = employee.Code
            });
        }


        /*UPDATE*/
        [HttpPut("users")]
        [ProducesResponseType(200, Type = typeof(EmployeeTDDto))]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        // Fiche employé : réservée à l'admin (RH). Le mot de passe ne passe jamais par ici (réinitialisation seulement).
        [Authorize(Roles = nameof(UserRole.Admin))]
        [Authorize(Policy = "NotDemo")]
        public IActionResult UpdateEmployee([FromBody] EmployeeTU eltsToUpdate)
        {
            if (eltsToUpdate == null) return BadRequest(ModelState);

            if (!_employeeInterface.EmployeeExists(eltsToUpdate.Code))
            {
                ModelState.AddModelError("", "L'employé n'existe pas.");
                return StatusCode(400, ModelState);
            }

            var invalid = ProfileRules.CheckSexe(eltsToUpdate.Sexe) ?? ProfileRules.CheckPersonalEmail(eltsToUpdate.PersonalEmail);
            if (invalid != null)
                return BadRequest(new { success = false, message = invalid });

            var current = _employeeInterface.GetEmployee(eltsToUpdate.Code);

            if (ProfileRules.Differs(eltsToUpdate.BirthDay, current.BirthDay))
            {
                var birthError = ProfileRules.CheckBirthDay(eltsToUpdate.BirthDay!.Value, _sessionCalendar.Today(), ProfileRules.EmployeeMinAge);
                if (birthError != null)
                    return BadRequest(new { success = false, message = birthError });
            }

            // Nom corrigé : l'adresse professionnelle suit le nom ; le code employé ne change jamais
            if (ProfileRules.Differs(eltsToUpdate.FirstName, current.FirstName) || ProfileRules.Differs(eltsToUpdate.LastName, current.LastName))
                eltsToUpdate.NewProfessionalEmail = _userService.GenerateUniqueEmail(
                    ProfileRules.Pick(eltsToUpdate.FirstName, current.FirstName),
                    ProfileRules.Pick(eltsToUpdate.LastName, current.LastName),
                    e => !string.Equals(e, current.ProfessionalEmail, StringComparison.OrdinalIgnoreCase)
                        && _userInterface.ProfessionalEmailExists(e));

            var employeeUpdated = _employeeInterface.UpdateEmployee(eltsToUpdate);

            if (employeeUpdated == null)
            {
                ModelState.AddModelError("", "Erreur lors de la modification de l'employé.");
                return StatusCode(500, ModelState);
            }

            // DTO de lecture : ni hash du mot de passe ni NAS dans la réponse
            var updatedDto = _mapper.Map<EmployeeTDDto>(employeeUpdated);
            FillStatus(updatedDto, employeeUpdated, _employeeInterface.GetAssignments(employeeUpdated.Code!) ?? []);
            return Ok(updatedDto);
        }

        [HttpPut("suspend")]
        [ProducesResponseType(200, Type = typeof(EmployeeTDDto))]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        [Authorize(Roles = nameof(UserRole.Admin))]
        [Authorize(Policy = "NotDemo")]
        public IActionResult SuspendEmployee([FromBody] SuspendEmployeeDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Code))
                return BadRequest(new { success = false, message = "Code de l'employé manquant." });

            var employee = _employeeInterface.GetEmployee(dto.Code);
            if (employee == null)
                return NotFound(new { success = false, message = "Employé introuvable." });

            if (employee.UserRole == UserRole.Admin)
                return this.Forbidden(ForbiddenCodes.ForbiddenRole, "Le compte admin ne peut pas être suspendu.");

            _employeeInterface.SetSuspended(employee.Code!, dto.IsSuspended);
            employee.IsSuspended = dto.IsSuspended;

            var suspendedDto = _mapper.Map<EmployeeTDDto>(employee);
            FillStatus(suspendedDto, employee, _employeeInterface.GetAssignments(employee.Code!) ?? []);
            return Ok(suspendedDto);
        }


        /*DELETE*/
    }
}
