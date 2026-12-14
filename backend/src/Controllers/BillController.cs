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
    public class BillController : ControllerBase
    {
        private readonly IBillInterface _billInterface;
        private readonly IUserInterface _userInterface;
        private readonly IClasseCourseInterface _classeCourseInterface;
        private readonly IUserCourseInterface _userClasseInterface;
        private readonly IBillService _billService;
        private readonly IMapper _mapper;

        public BillController(IBillInterface billInterface, IUserInterface userInterface,
            IClasseCourseInterface classeCourseInterface, IUserCourseInterface userClasseInterface,
            IBillService billService, IMapper mapper)
        {
            _billInterface = billInterface;
            _userInterface = userInterface;
            _classeCourseInterface = classeCourseInterface;
            _userClasseInterface = userClasseInterface;
            _billService = billService;
            _mapper = mapper;
        }

        /*CREATE*/
        [HttpPost("bills")]
        [ProducesResponseType(200, Type = typeof(Bills))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Cashier)}")]
        public IActionResult CreateBill([FromBody] BillDto billToCreate)
        {
            if (this.IsDemo() && !_userInterface.AreDemoStudents([billToCreate.PermanentCode]))
                return this.DemoScopeForbidden();

            if (!_userInterface.StudentExists(billToCreate.PermanentCode))
                return this.NotFoundError("Étudiant introuvable.");

            if (_billInterface.BillExists(billToCreate.SessionStudy, billToCreate.YearStudy, billToCreate.PermanentCode))
                return this.ConflictError("Cette facture existe déjà.");

            var allUserCourses = _billInterface.GetSessionBill(billToCreate.PermanentCode, billToCreate.YearStudy, billToCreate.SessionStudy);
            var courseName = allUserCourses.Select(auc => auc.CourseName).ToList();
            var courses = _classeCourseInterface.GetSessionCourses(billToCreate.SessionStudy, billToCreate.YearStudy, courseName);

            // Rien à facturer : c'est la demande qui n'a pas de sens pour cette session (400), pas un conflit
            if (courses.Count == 0)
                return this.BadRequestError("Aucun cours inscrit pour cette session : facture impossible.");

            var amount = _billService.CalculateAmount(courses);
            billToCreate.Amount = amount;
            var billMap = _mapper.Map<Bills>(billToCreate);
            var billCreated = _billInterface.CreateBill(billMap);

            return Ok(billCreated);
        }

        /*READ*/
        [HttpGet("bills")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<BillDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Cashier)}")]
        public IActionResult GetBills()
        {
            var bills = _mapper.Map<List<BillDto>>(_billInterface.GetBills());

            return Ok(bills);
        }

        [HttpGet("expiredBills")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<BillDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Cashier)}")]
        public IActionResult GetExpiredBills()
        {
            var expiredBills = _mapper.Map<List<BillDto>>(_billInterface.GetExpiredBills());

            return Ok(expiredBills);
        }

        [HttpGet("billsPaidLate")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<BillDto>))]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Cashier)}")]
        public IActionResult GetBillsPaidLate()
        {
            var billsPaidLate = _mapper.Map<List<BillDto>>(_billInterface.GetBillsPaidLate());

            return Ok(billsPaidLate);
        }

        [HttpGet("bills/{permanentCode}")]
        [ProducesResponseType(200, Type = typeof(IEnumerable<BillDto>))]
        [ProducesResponseType(400)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Cashier)}, {nameof(UserRole.Student)}")]
        [Authorize(Policy = "ActiveStudent")]
        public IActionResult GetStudentBills(string permanentCode)
        {
            if (!this.IsOwnerOrStaff(permanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez consulter que vos propres données.");

            if (!_userInterface.StudentExists(permanentCode))
                return this.NotFoundError("Étudiant introuvable.");

            var studentBills = _mapper.Map<List<BillDto>>(_billInterface.GetStudentBills(permanentCode.Trim()));

            return Ok(studentBills);
        }

        /*UPDATE*/
        [HttpPut("bills")]
        [ProducesResponseType(200, Type = typeof(Bills))]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Director)}, {nameof(UserRole.Secretary)}, {nameof(UserRole.Cashier)}")]
        public IActionResult UpdateBill([FromBody] BillDto billToUpdate)
        {
            if (this.IsDemo() && !_userInterface.AreDemoStudents([billToUpdate.PermanentCode]))
                return this.DemoScopeForbidden();

            if (!_userInterface.StudentExists(billToUpdate.PermanentCode))
                return this.NotFoundError("Étudiant introuvable.");

            var amount = 0.0;
            var allUserCourses = _billInterface.GetSessionBill(billToUpdate.PermanentCode, billToUpdate.YearStudy, billToUpdate.SessionStudy);
            var courseName = allUserCourses.Select(auc => auc.CourseName).ToList();
            var courses = _classeCourseInterface.GetSessionCourses(billToUpdate.SessionStudy, billToUpdate.YearStudy, courseName);

            if (courses.Count > 0)
                amount = _billService.CalculateAmount(courses);

            billToUpdate.Amount = amount;
            var billMap = _mapper.Map<Bills>(billToUpdate);
            // Plus aucun cours facturé : la facture est supprimée au lieu de rester à 0 $
            var billKept = _billInterface.UpdateBill(billMap) > 0;

            return this.Done(billKept
                ? "Facture mise à jour."
                : "Facture supprimée : plus aucun cours facturé pour cette session.");
        }

        [HttpPut("pay")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(500)]
        [Authorize(Roles = $"{nameof(UserRole.Admin)}, {nameof(UserRole.Cashier)}, {nameof(UserRole.Student)}")]
        [Authorize(Policy = "ActiveStudent")]
        public async Task<IActionResult> PayTheBillAsync([FromBody] BillToUpdateDto billToUpdate)
        {
            if (!this.IsOwnerOrStaff(billToUpdate.PermanentCode))
                return this.Forbidden(ForbiddenCodes.NotOwner, "Vous ne pouvez payer que vos propres factures.");

            if (this.IsDemo() && !_userInterface.AreDemoStudents([billToUpdate.PermanentCode]))
                return this.DemoScopeForbidden();

            if (!_userInterface.StudentExists(billToUpdate.PermanentCode))
                return this.NotFoundError("Étudiant introuvable.");

            var lineModified = await _billInterface.PayTheBill(billToUpdate);

            // 0 ligne : aucune facture pour cette session et cette année (ce n'est pas une panne)
            if (lineModified == 0)
                return this.NotFoundError("Aucune facture pour cette session et cette année.");

            return this.Done("Paiement enregistré.");
        }


        /*DELETE*/
    }
}
