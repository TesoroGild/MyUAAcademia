using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BulletinController : ControllerBase
    {
        private readonly IBulletinInterface _bulletinInterface;
        public readonly ICourseInterface _courseInterface;
        private readonly IUserInterface _userInterface;
        private readonly IUserCourseInterface _userCourseInterface;
        private readonly IClasseCourseInterface _classeCourseInterface;

        private readonly IBulletinService _bulletinService;
        private readonly ISchoolReportService _schoolReportService;

        private readonly IMapper _mapper;

        public BulletinController(IBulletinInterface bulletinInterface, ICourseInterface courseInterface,
            IUserInterface userInterface, IUserCourseInterface userCourseInterface,
            IClasseCourseInterface classeCourseInterface, IBulletinService bulletinService,
            ISchoolReportService schoolReportService, IMapper mapper)
        {
            _bulletinInterface = bulletinInterface;
            _courseInterface = courseInterface;
            _classeCourseInterface = classeCourseInterface;
            _userInterface = userInterface;
            _userCourseInterface = userCourseInterface;
            _bulletinService = bulletinService;
            _schoolReportService = schoolReportService;
            _mapper = mapper;
        }

        /*CREATE*/

        /*READ*/
        [HttpGet("bulletins")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<Bulletins>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Cashier)}, {nameof(UserRole.Secretary)}")]
        public IActionResult GetBulletins()
        {
            var bulletins = _bulletinInterface.GetBulletins();

            return Ok(bulletins);
        }

        [HttpPost("course-mention")]
        [ProducesResponseType(200, Type = typeof(string))]
        [ProducesResponseType(400)]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetCourseMention(SchoolReportKeysDto schoolReportKeys)
        {
            if (!this.IsOwnerOrStaff(schoolReportKeys.PermanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");

            var courseGrade = _bulletinInterface.GetCourseMention(schoolReportKeys);

            if (courseGrade is null)
                return this.NotFoundError("Aucune note trouvée pour ce cours.");

            return Ok(courseGrade);
        }

        [HttpGet("bulletin/{permanentCode}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<BulletinResponse>))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Cashier)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Student)}")]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetStudentBulletin(string permanentCode)
        {
            if (!this.IsOwnerOrStaff(permanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");
            if (!_bulletinInterface.BulletinExists(permanentCode))
                return this.NotFoundError("Aucun bulletin : aucune note n'a encore été enregistrée pour cet étudiant.");

            var studentBulletin = _bulletinInterface.GetStudentBulletin(permanentCode);
            var list1Sorted = studentBulletin.OrderBy(l1s => l1s.Sigle);
            var studentBulletinMap = _mapper.Map<List<BulletinDto>>(list1Sorted);

            var classesCoursesId = _userCourseInterface.GetStudentClasseCourse(permanentCode);
            var bulletinCourses = _classeCourseInterface.GetClasseCourseById(classesCoursesId);

            var courseIds = bulletinCourses
                .OrderBy(bc => bc.CourseId)
                .Select(bc => bc.CourseId)
                .ToList();
            var courses = _courseInterface.GetSigleName(courseIds);

            var schoolReport = _schoolReportService.CreateSchoolReport(studentBulletinMap, bulletinCourses, courses);
            var average = _bulletinService.CalculateAverage(studentBulletin);

            var bulletin = new BulletinResponse
            {
                Bulletins = schoolReport,
                Average = average
            };

            return Ok(bulletin);
        }


        /*UPDATE*/
        [HttpPut("bulletins")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        public async Task<IActionResult> UpdateBulletin([FromBody] List<BulletinDto> bulletinsToUpdate)
        {
            if (this.IsDemo() && !_userInterface.AreDemoStudents(bulletinsToUpdate.Select(b => b.PermanentCode)))
                return this.DemoScopeForbidden();

            // Tout ou rien : le lot est vérifié en entier avant la première écriture, et un refus nomme les lignes en cause
            var unknownStudents = bulletinsToUpdate
                .Select(b => b.PermanentCode)
                .Distinct()
                .Where(code => !_userInterface.StudentExists(code))
                .ToList();
            if (unknownStudents.Count > 0)
                return this.NotFoundError(
                    $"Étudiants introuvables : {ControllerExtensions.ListForMessage(unknownStudents)}. Aucune note n'a été enregistrée.",
                    errors: new { permanentCodes = unknownStudents });

            // Étudiant existant mais non inscrit à ce cours : pas de ligne de bulletin à noter
            var notRegistered = bulletinsToUpdate
                .Where(b => !_bulletinInterface.CourseExists(b.PermanentCode, b.Sigle))
                .Select(b => $"{b.PermanentCode} ({b.Sigle})")
                .Distinct()
                .ToList();
            if (notRegistered.Count > 0)
                return this.NotFoundError(
                    $"Aucune inscription à ce cours pour : {ControllerExtensions.ListForMessage(notRegistered)}. Aucune note n'a été enregistrée.",
                    errors: new { bulletins = notRegistered });

            // Un professeur ne note que les étudiants de ses propres séances, pour le cours qu'il y donne
            if (User.IsInRole(nameof(UserRole.Professor)))
            {
                var professorCode = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
                var notHis = bulletinsToUpdate
                    .Where(b => !_userCourseInterface.IsTaughtBy(b.PermanentCode, b.Sigle, professorCode))
                    .Select(b => $"{b.PermanentCode} ({b.Sigle})")
                    .Distinct()
                    .ToList();
                if (notHis.Count > 0)
                    return this.Error(StatusCodes.Status403Forbidden,
                        $"Vous ne pouvez noter que les étudiants de vos séances : {ControllerExtensions.ListForMessage(notHis)}. Aucune note n'a été enregistrée.",
                        ForbiddenCodes.NotOwner, new { bulletins = notHis });
            }

            foreach (var bulletinToUpdate in bulletinsToUpdate)
                if (bulletinToUpdate.Grade > 0 && bulletinToUpdate.Mention == null)
                    bulletinToUpdate.Mention = _bulletinService.SetMention(bulletinToUpdate.Grade);

            // Tout le lot en une écriture : une panne de base n'enregistre aucune note et remonte au gestionnaire global (500)
            await _bulletinInterface.UpdateBulletins(_mapper.Map<List<Bulletins>>(bulletinsToUpdate));

            return this.Done("Notes enregistrées.");
        }
    }
}
