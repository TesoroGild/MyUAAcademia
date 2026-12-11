using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Enums;
using MyUAAcademiaB.Helper;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;
using System.Security.Claims;

namespace MyUAAcademiaB.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserCourseController(IClasseCourseInterface classeCourseInterface, IUserCourseInterface userCourseInterface,
        ICourseInterface courseInterface, IUserCourseService userCourseService, IUserInterface userInterface) : ControllerBase
    {
        private readonly IUserInterface _userInterface = userInterface;
        private readonly IClasseCourseInterface _classeCourseInterface = classeCourseInterface;
        private readonly IUserCourseInterface _userCourseInterface = userCourseInterface;
        private readonly ICourseInterface _courseInterface = courseInterface;
        private readonly IUserCourseService _userCourseService = userCourseService;

        /*CREATE*/
        [HttpPost("students-courses")]
        [ProducesResponseType(200, Type = typeof(bool))]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Director)},{nameof(UserRole.Student)}, {nameof(UserRole.Secretary)}")]
        [Authorize(Policy = "ActiveStudent")]
        public async Task<IActionResult> RegisterStudentsToCourse([FromBody] UsersCoursesList userCourseToCreate)
        {
            if (userCourseToCreate == null) return BadRequest(ModelState);

            if (userCourseToCreate.PermanentCodes.Any(code => !this.IsOwnerOrStaff(code)))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez inscrire que vous-même.");

            if (this.IsDemo() && !_userInterface.AreDemoStudents(userCourseToCreate.PermanentCodes))
                return this.DemoScopeForbidden();

            var isStaff = User.IsStaff();
            var actor = new RegistrationActor(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", isStaff);

            var result = await _userCourseService.UpdateRegistrationsAsync(actor, userCourseToCreate);

            return result.Outcome switch
            {
                ReviewOutcome.Ok => Ok(true),
                ReviewOutcome.BadRequest => BadRequest(new { success = false, code = result.Code, message = result.Message }),
                ReviewOutcome.NotFound => NotFound(new { success = false, message = result.Message }),
                ReviewOutcome.Conflict => Conflict(new { success = false, code = result.Code, message = result.Message }),
                _ => StatusCode(500)
            };
        }


        /*READ*/
        [HttpGet("student-courses/{permanentCode}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<ClassesCourses>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.Director)},{nameof(UserRole.Student)}, {nameof(UserRole.Secretary)}")]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetStudentClasseCourse(string permanentCode)
        {
            if (!this.IsOwnerOrStaff(permanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");
            if (string.IsNullOrEmpty(permanentCode)) return BadRequest(ModelState);
            var studentClassesCoursesId = _userCourseInterface.GetStudentClasseCourse(permanentCode);
            var studentCoursesSigle = _classeCourseInterface.GetCoursesSigle(studentClassesCoursesId.ToList());
            var studentCourses = _courseInterface.GetProgramCoursesBySigle(studentCoursesSigle.ToList());

            return Ok(studentCourses);
        }
    }
}