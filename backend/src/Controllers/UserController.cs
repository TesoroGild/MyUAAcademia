using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.StaticFiles;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Data;
using System.Security.Claims;

namespace MyUAAcademiaB.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController(IUserInterface userInterface, IUserService userService,
        IMapper mapper, IAuthService authService, IUserProgramInterface userProgramInterface,
        IFileService fileService, IUserCourseInterface userCourseInterface, IClasseCourseInterface classeCourseInterface,
        IBulletinInterface bulletinInterface, IUserProgramService userProgramService, IEmployeeInterface employeeInterface,
        ISessionCalendar sessionCalendar, ILogger<UserController> logger) : ControllerBase
    {
        private readonly IAuthService _authService = authService;
        private readonly IUserInterface _userInterface = userInterface;
        private readonly IUserService _userService = userService;
        private readonly IUserProgramInterface _userProgramInterface = userProgramInterface;
        private readonly IUserProgramService _userProgramService = userProgramService;
        private readonly IMapper _mapper = mapper;
        private readonly IFileService _fileService = fileService;
        private readonly IClasseCourseInterface _classeCourseInterface = classeCourseInterface;
        private readonly IUserCourseInterface _userCourseInterface = userCourseInterface;
        private readonly IBulletinInterface _bulletinInterface = bulletinInterface;
        private readonly IEmployeeInterface _employeeInterface = employeeInterface;
        private readonly ISessionCalendar _sessionCalendar = sessionCalendar;   // « aujourd'hui » en heure de Toronto
        private readonly ILogger<UserController> _logger = logger;

        private static readonly Dictionary<string, string> ViewableTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png"
        };

        //EXIST
        [HttpPost("exist")]
        [ProducesResponseType(200, Type = typeof(VerifiedUserDto))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Student)}")]
        public IActionResult GetUser([FromBody] ExistCredentialsDto credentials)
        {
            if (!_userInterface.UserExistsV1(credentials.Code, credentials.Email))
                return BadRequest(new
                {
                    success = false,
                    message = "Aucun compte associé."
                });

            var student = _userInterface.GetUser(credentials.Code);

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(new VerifiedUserDto
            {
                FirstName = student.FirstName,
                LastName = student.LastName,
                UserRole = student.UserRole,
                UserCode = student.PermanentCode
            });
        }


        /*CREATE*/
        [HttpPost("student")]
        [EnableRateLimiting("signup")]
        [ProducesResponseType(200, Type = typeof(StudentCreatedDto))]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        [AllowAnonymous]
        public async Task<IActionResult> CreateStudent([FromForm] UserTCDto studentTocreate)
        {
            if (studentTocreate == null) return BadRequest(ModelState);

            var isStaff = User.IsInRole(nameof(UserRole.Admin))
                || User.IsInRole(nameof(UserRole.Director))
                || User.IsInRole(nameof(UserRole.Secretary));

            if (User.Identity?.IsAuthenticated == true && !isStaff)
                return this.Forbidden(ForbiddenCodes.ForbiddenRole, "Action non autorisée pour votre rôle.");

            var titles = studentTocreate.ProgramTitle ?? [];

            if (titles.Length > 0)
            {
                var check = _userProgramService.ValidateTitles(titles);
                if (check.Outcome != ReviewOutcome.Ok)
                    return BadRequest(new { success = false, message = check.Message });
            }

            var uploads = new[] { studentTocreate.IdentityProof, studentTocreate.Picture, studentTocreate.SchoolTranscript };
            if (uploads.Any(f => f != null && !_fileService.IsAcceptable(f)))
                return BadRequest(new { success = false, message = "Fichier non accepté (PDF, JPG ou PNG, 5 Mo maximum)." });

            string plainPassword;
            if (!string.IsNullOrWhiteSpace(studentTocreate.Password))
            {
                if (!PasswordPolicy.IsValid(studentTocreate.Password))
                    return BadRequest(new { message = PasswordPolicy.Message });
                plainPassword = studentTocreate.Password;
            }
            else
            {
                if (!isStaff)
                    return BadRequest(new { success = false, message = "Mot de passe requis." });
                plainPassword = _userService.SetFirstPasssword(studentTocreate.LastName, studentTocreate.FirstName);
            }

            var birthError = ProfileRules.CheckBirthDay(studentTocreate.BirthDay, _sessionCalendar.Today(), ProfileRules.StudentMinAge);
            if (birthError != null)
                return BadRequest(new { success = false, message = birthError });

            var permanentCode = _userService.GeneratePermanentCode(studentTocreate.LastName, studentTocreate.FirstName, studentTocreate.BirthDay, studentTocreate.Sexe);
            var studentExist = _userInterface.StudentExists(permanentCode);

            if (studentExist)
                return StatusCode(422, new { success = false, message = "L'étudiant existe déjà." });

            if (!ModelState.IsValid) return BadRequest(ModelState);

            studentTocreate.PermanentCode = permanentCode;
            var email = _userService.GenerateUniqueEmail(studentTocreate.FirstName, studentTocreate.LastName, _userInterface.ProfessionalEmailExists);
            var studentMap = _mapper.Map<Users>(studentTocreate);
            studentMap.UserRole = UserRole.Student;
            studentMap.Pwd = _authService.HashPassword(permanentCode, plainPassword);
            studentMap.ProfessionalEmail = email;

            // Tout ou rien : compte, candidatures et documents. Sinon un compte à moitié créé bloquerait
            // l'étudiant (422 « existe déjà » à la tentative suivante).
            await using var transaction = await _userInterface.BeginTransactionAsync();
            try
            {
                var studentCreated = _userInterface.CreateStudent(studentMap)
                    ?? throw new InvalidOperationException("Le compte n'a pas pu être créé.");

                if (titles.Length > 0)
                {
                    var appliedBy = isStaff ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;
                    var applied = _userProgramService.Apply(studentCreated.PermanentCode, appliedBy, titles);
                    if (applied.Outcome != ReviewOutcome.Ok)
                        throw new InvalidOperationException($"Candidatures refusées : {applied.Message}");
                }

                if (studentTocreate.IdentityProof != null)
                    await _fileService.SaveFileAsync(studentTocreate.IdentityProof, "StudentsAdmission", permanentCode, "Preuve d'identité");
                if (studentTocreate.Picture != null)
                    await _fileService.SaveFileAsync(studentTocreate.Picture, "StudentsAdmission", permanentCode, "Photo");
                if (studentTocreate.SchoolTranscript != null)
                    await _fileService.SaveFileAsync(studentTocreate.SchoolTranscript, "StudentsAdmission", permanentCode, "Relevés scolaires");

                await transaction.CommitAsync();

                return Ok(new StudentCreatedDto(studentCreated.PermanentCode, studentCreated.FirstName, studentCreated.LastName, studentCreated.PersonalEmail));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _fileService.DeleteAdmissionFolder(permanentCode);
                _logger.LogError(ex, "Inscription annulée pour {PermanentCode}", permanentCode);

                return StatusCode(500, new { success = false, message = "Inscription impossible pour le moment : aucun compte n'a été créé. Réessayez." });
            }
        }


        /*READ*/
        [HttpGet("students")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<UserTDDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetStudents([FromQuery] DossierStatus? dossierStatus)
        {
            if (dossierStatus.HasValue && !Enum.IsDefined(dossierStatus.Value)) return BadRequest();

            var students = _mapper.Map<List<UserTDDto>>(_userInterface.GetStudents());
            var counts = _userProgramInterface.GetApplicationCounts();
            var programs = _userProgramInterface.GetStudentProgramSummaries();

            return Ok(_userService.AttachDossierInfo(students, counts, dossierStatus, programs));
        }

        [HttpGet("studentsV2")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<UserV2Dto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetStudentsV2()
        {
            var studentsV2 = _mapper.Map<List<UserV2Dto>>(_userInterface.GetStudentsV2());

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(studentsV2);
        }

        [HttpGet("students/{permanentCode}")]
        [ProducesResponseType(200, Type = typeof(UserTDDto))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Student)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetStudent(string permanentCode)
        {
            if (!this.IsOwnerOrStaff(permanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");
            if (User.IsStudentAccessingOther(permanentCode)) return this.Forbidden(ForbiddenCodes.NotOwner, "Accès refusé.");
            if (!_userInterface.StudentExists(permanentCode)) return NotFound();

            var student = _mapper.Map<UserTDDto>(_userInterface.GetUser(permanentCode));

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(student);
        }

        [HttpGet("files/{permanentCode}")]
        [ProducesResponseType(200, Type = typeof(FilesDto))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Student)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetAdmisionFiles(string permanentCode)
        {
            if (!this.IsOwnerOrStaff(permanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");
            if (!_userInterface.StudentExists(permanentCode)) return NotFound();

            var studentFiles = _fileService.GetFiles(permanentCode, "StudentsAdmission");
            foreach (var file in studentFiles)
            {
                file.Url = Url.Action(nameof(ViewAdmissionFile), new { permanentCode, fileName = file.FileName }) ?? "";
            }

            return Ok(studentFiles);
        }

        [HttpGet("files/{permanentCode}/{fileName}/view")]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Student)}")]
        public IActionResult ViewAdmissionFile(string permanentCode, string fileName)
        {
            if (!this.IsOwnerOrStaff(permanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres documents.");

            var safeName = Path.GetFileName(fileName);
            if (!ViewableTypes.TryGetValue(Path.GetExtension(safeName), out var contentType))
                return StatusCode(415, new { success = false, message = "Type de document non pris en charge." });

            var path = _fileService.GetAdmissionFilePath(permanentCode, safeName);
            if (path == null)
                return NotFound(new { message = "Document introuvable." });

            Response.Headers.ContentDisposition = "inline";
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return PhysicalFile(path, contentType);
        }

        [HttpGet("users")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<UserTCDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetUsers()
        {
            var users = _mapper.Map<List<UserTCDto>>(_userInterface.GetUsers());

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(users);
        }

        [HttpPost("usersByUsername")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<UserTCDto>))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetUsersByName([FromBody] string userName)
        {
            if (userName == null || userName == "") return BadRequest("Invalid username.");

            var students = _mapper.Map<List<UserTCDto>>(_userInterface.GetUsersByName(userName));

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(students);
        }

        [HttpGet("program/{classeCourseId}")]
        [ProducesResponseType(200)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        public IActionResult GetStudentInClasseCourse(int classeCourseId)
        {
            var courseExist = _classeCourseInterface.IsClasseExist(classeCourseId + "");

            if (!courseExist)
            {
                ModelState.AddModelError("", "Aucun cours trouvé.");
                return StatusCode(404, ModelState);
            }

            List<int> classeCourseIds = new List<int>();
            classeCourseIds.Add(classeCourseId);
            //verif si l'etudiant a deja une note dans bulletin
            var permanentCodes = _userCourseInterface.GetPermanentCodes(classeCourseId + "");
            var test = _classeCourseInterface.GetCoursesSigle(classeCourseIds);
            var schoolReports = _bulletinInterface.GetStudentsCourseBulletin(test, permanentCodes);
            var students = _userInterface.GetStudentsByCodes(permanentCodes);

            var studentsAndNotes = students
                .Select(s => new
                {
                    PermanentCode = s.PermanentCode,
                    FirstName = s.FirstName,
                    LastName = s.LastName,
                    Grade = schoolReports.FirstOrDefault(sr => sr.PermanentCode == s.PermanentCode)?.Grade,
                    Mention = schoolReports.FirstOrDefault(sr => sr.PermanentCode == s.PermanentCode)?.Mention,
                })
                .ToList();

            return Ok(studentsAndNotes);
        }

        [HttpGet("pending-counts")]
        [ProducesResponseType(200, Type = typeof(PendingCountsDto))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetPendingCounts() =>
        Ok(new PendingCountsDto(_userProgramService.CountStudentsToProcess()));


        /*UPDATE*/
        [HttpPut("students")]
        [ProducesResponseType(200, Type = typeof(UserTDDto))]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Student)}")]
        public IActionResult UpdateStudent([FromBody] SStudentEltToUpdate eltToUpdate)
        {
            if (eltToUpdate == null) return BadRequest(ModelState);

            if (!this.IsOwnerOrStaff(eltToUpdate.PermanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez modifier que vos propres données.");

            if (this.IsDemo() && !_userInterface.AreDemoStudents([eltToUpdate.PermanentCode]))
                return this.DemoScopeForbidden();

            if (!_userInterface.StudentExists(eltToUpdate.PermanentCode))
            {
                ModelState.AddModelError("", "L'étudiant n'existe pas.");
                return StatusCode(400, ModelState);
            }

            var invalid = ProfileRules.CheckSexe(eltToUpdate.Sexe) ?? ProfileRules.CheckPersonalEmail(eltToUpdate.PersonalEmail);
            if (invalid != null)
                return BadRequest(new { success = false, message = invalid });

            var identityResult = ApplyStudentIdentityRules(eltToUpdate);
            if (identityResult != null) return identityResult;

            if (!string.IsNullOrWhiteSpace(eltToUpdate.Pwd))
            {
                if (!User.IsInRole(nameof(UserRole.Student)))
                    return this.Forbidden(ForbiddenCodes.ForbiddenRole, "Seul l'étudiant peut changer son mot de passe.");
                if (User.HasClaim(ForbiddenCodes.DemoClaim, "true"))
                    return this.Forbidden(ForbiddenCodes.DemoAccount, "Ce compte est un compte de démonstration : son mot de passe ne peut pas être modifié.");
                if (!PasswordPolicy.IsValid(eltToUpdate.Pwd))
                    return BadRequest(new { success = false, message = PasswordPolicy.Message });

                var ownCode = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                eltToUpdate.Pwd = _authService.HashPassword(ownCode, eltToUpdate.Pwd);
            }

            var studentUpdated = _userInterface.UpdateStudentProfile(eltToUpdate);

            if (studentUpdated == null)
            {
                ModelState.AddModelError("", "Erreur lors de la modification de l'étudiant.");
                return StatusCode(500, ModelState);
            }

            return Ok(_mapper.Map<UserTDDto>(studentUpdated));
        }

        // Identité de l'étudiant (nom, naissance, sexe, nationalité, statut légal) : le registrariat la corrige,
        // l'étudiant non. Une valeur identique à celle en base est tolérée. Le code permanent ne change jamais.
        private IActionResult? ApplyStudentIdentityRules(SStudentEltToUpdate elt)
        {
            var sent = elt.FirstName != null || elt.LastName != null || elt.Nationality != null
                || elt.BirthDay.HasValue || elt.Sexe.HasValue || elt.LegalStatus.HasValue;
            if (!sent) return null;

            var current = _userInterface.GetUser(elt.PermanentCode);
            var nameChanged = ProfileRules.Differs(elt.FirstName, current.FirstName) || ProfileRules.Differs(elt.LastName, current.LastName);
            var birthChanged = ProfileRules.Differs(elt.BirthDay, current.BirthDay);
            var changed = nameChanged || birthChanged
                || ProfileRules.Differs(elt.Nationality, current.Nationality)
                || ProfileRules.Differs(elt.Sexe, current.Sexe)
                || ProfileRules.Differs(elt.LegalStatus, current.LegalStatus);

            if (User.IsInRole(nameof(UserRole.Student)))
            {
                if (changed)
                    return this.Forbidden(ForbiddenCodes.ForbiddenRole, "Ces informations ne peuvent être modifiées que par le registrariat.");

                // Valeurs identiques : on ne les écrit pas
                elt.FirstName = elt.LastName = elt.Nationality = null;
                elt.BirthDay = null;
                elt.Sexe = null;
                elt.LegalStatus = null;
                return null;
            }

            if (birthChanged)
            {
                var birthError = ProfileRules.CheckBirthDay(elt.BirthDay!.Value, _sessionCalendar.Today(), ProfileRules.StudentMinAge);
                if (birthError != null) return BadRequest(new { success = false, message = birthError });
            }

            // Nom corrigé : l'adresse professionnelle suit le nom (son ancienne adresse ne compte pas comme prise)
            if (nameChanged)
                elt.NewProfessionalEmail = _userService.GenerateUniqueEmail(
                    ProfileRules.Pick(elt.FirstName, current.FirstName),
                    ProfileRules.Pick(elt.LastName, current.LastName),
                    e => !string.Equals(e, current.ProfessionalEmail, StringComparison.OrdinalIgnoreCase)
                        && _userInterface.ProfessionalEmailExists(e));

            return null;
        }

        /*DELETE*/
        [HttpDelete("delete/{permanentCode}")]
        [ProducesResponseType(200, Type = typeof(Users))]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}")]
        [Authorize(Policy = "NotDemo")]
        public IActionResult DeleteStudentTest(string permanentCode)
        {
            if (string.IsNullOrEmpty(permanentCode)) return BadRequest(ModelState);

            if (!_userInterface.StudentExists(permanentCode))
            {
                ModelState.AddModelError("", "L'étudiant n'existe pas.");
                return StatusCode(400, ModelState);
            }

            var studentProgram = _userProgramInterface.DeleteStudent(permanentCode);

            if (studentProgram)
            {
                var studentUpdated = _userInterface.DeleteStudentTest(permanentCode);

                if (!studentUpdated)
                {
                    ModelState.AddModelError("", "Erreur lors de la suppression de l'étudiant.");
                    return StatusCode(500, ModelState);
                }

                return Ok(studentUpdated);
            }
            else
            {
                ModelState.AddModelError("", "Erreur lors de la suppression de l'étudiant.");
                return StatusCode(500, ModelState);
            }

        }
    }

}
