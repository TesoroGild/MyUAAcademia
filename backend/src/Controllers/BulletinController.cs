using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok(bulletins);
        }

        [HttpPost("course-mention")]
        [ProducesResponseType(200, Type = typeof(string))]
        [ProducesResponseType(400)]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetCourseMention(SchoolReportKeysDto schoolReportKeys)
        {
            if (schoolReportKeys == null) return BadRequest(ModelState);

            if (!this.IsOwnerOrStaff(schoolReportKeys.PermanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");

            var courseGrade = _bulletinInterface.GetCourseMention(schoolReportKeys);

            if (courseGrade is null)
            {
                return NotFound(new { message = "Aucun élement trouvé." });
            }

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
            if (string.IsNullOrEmpty(permanentCode)) return BadRequest(ModelState);
            if (!_bulletinInterface.BulletinExists(permanentCode)) return NotFound();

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

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var bulletin = new BulletinResponse
            {
                Bulletins = schoolReport,
                Average = average
            };

            return Ok(bulletin);
        }


        /*UPDATE*/
        [HttpPut("bulletins")]
        [ProducesResponseType(200, Type = typeof(bool))]
        [ProducesResponseType(207)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Professor)}")]
        public async Task<IActionResult> UpdateBulletin([FromBody] List<BulletinDto> bulletinsToUpdate)
        {
            if (bulletinsToUpdate == null) return BadRequest(ModelState);

            if (this.IsDemo() && !_userInterface.AreDemoStudents(bulletinsToUpdate.Select(b => b.PermanentCode)))
                return this.DemoScopeForbidden();

            var invalidStudent = 0;
            var updatesFailed = 0;
            var student404 = new List<string>();
            var bull500 = new List<string>();

            foreach (var bulletinToUpdate in bulletinsToUpdate)
            {
                if (!_userInterface.StudentExists(bulletinToUpdate.PermanentCode))
                {
                    invalidStudent++;
                    student404.Add(bulletinToUpdate.PermanentCode);
                }
                else
                {
                    if (bulletinToUpdate.Grade > 0 && bulletinToUpdate.Mention == null)
                    {
                        bulletinToUpdate.Mention = _bulletinService.SetMention(bulletinToUpdate.Grade);
                    }

                    var bulletinMap = _mapper.Map<Bulletins>(bulletinToUpdate);
                    var res = await _bulletinInterface.UpdateBulletin(bulletinMap);

                    if (res <= 0) updatesFailed++;
                }
            }

            if (invalidStudent != 0 || updatesFailed != 0)
            {
                if (invalidStudent == bulletinsToUpdate.Count)
                {
                    ModelState.AddModelError("", "Etudiants non existants!.");
                    return StatusCode(400, ModelState);
                }
                else if (updatesFailed == bulletinsToUpdate.Count)
                {
                    ModelState.AddModelError("", "Erreur lors de l'ajout des notes!.");
                    return StatusCode(500, ModelState);
                }
                else
                {
                    return StatusCode(207, new
                    {
                        message = "Etudiants non existants!",
                        failedItems = student404
                    });
                }
            }

            return Ok(false);
        }
    }
}
