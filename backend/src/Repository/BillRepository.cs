using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Repository
{
    public class BillRepository : IBillInterface
    {
        private readonly DataContext _context;
        public BillRepository(DataContext context)
        {
            _context = context;
        }

        public bool BillExists(string sessionStudent, string yearStudy, string permanentCode)
        {
            return _context.Bills.Any(bi => bi.SessionStudy == sessionStudent
            && bi.YearStudy == yearStudy && bi.PermanentCode == permanentCode);
        }

        public bool BillExists(string sessionStudent, string yearStudy, string permanentCode, string programTitle)
        {
            return _context.Bills.Any(bi => bi.SessionStudy == sessionStudent
            && bi.YearStudy == yearStudy && bi.PermanentCode == permanentCode && bi.ProgramTitle == programTitle);
        }

        /*CREATE*/
        public Bills CreateBill(Bills bill)
        {
            _context.Add(bill);
            _context.SaveChanges();
            return bill;
        }

        /*READ*/
        public ICollection<Bills> GetBills()
        {
            return _context.Bills.OrderByDescending(bi => bi.DeadLine)
                .ToList();
        }

        public ICollection<Bills> GetExpiredBills()
        {
            return _context.Bills.Where(bi => bi.DeadLine < DateTime.UtcNow)
                .OrderByDescending(bi => bi.DeadLine)
                .ToList();
        }

        public ICollection<Bills> GetBillsPaidLate()
        {
            return _context.Bills.Where(bi => bi.DeadLine < bi.DateOfPaiement)
                .OrderByDescending(bi => bi.DeadLine)
                .ToList();
        }

        public ICollection<BillCoursePrice> GetSessionBill(string permanentCode, string yearCourse, string sessionCourse)
        {
            var coursesId = _context.UserCourses.Where(sc => sc.PermanentCode == permanentCode)
                .Select(sc => sc.CCourseId)
                .ToList();

            var courses = _context.ClassesCourses
                .Where(cc => coursesId.Contains(cc.Id)
                    && cc.SessionCourse == sessionCourse
                    && cc.YearCourse == yearCourse)
                .Select(cc => new BillCoursePrice
                {
                    CourseName = cc.Course.FullName,
                    Price = cc.Course.Price
                })
                .ToList();

            return courses;
        }

        public ICollection<BillCoursePrice> GetCoursesToDropOnBill(string permanentCode, string yearCourse, string sessionCourse, ICollection<int> coursesToDrop)
        {
            var coursesId = _context.UserCourses.Where(uc => uc.PermanentCode == permanentCode)
                .Where(uc => coursesToDrop.Contains(uc.CCourseId))
                .Select(uc => uc.CCourseId)
                .ToList();

            var courses = _context.ClassesCourses
                .Where(cc => coursesId.Contains(cc.Id)
                    && cc.SessionCourse == sessionCourse
                    && cc.YearCourse == yearCourse)
                .Select(cc => new BillCoursePrice
                {
                    CourseName = cc.Course.FullName,
                    Price = cc.Course.Price
                })
                .ToList();

            return courses;
        }

        public ICollection<Bills> GetStudentBills(string permanentCode)
        {
            return _context.Bills.Where(bi => bi.PermanentCode == permanentCode.Trim())
                .OrderByDescending(bi => bi.DateOfIssue)
                .ToList();
        }

        public Bills GetStudentSessionYearProgramBill(string permanentCode, string yearCourse, string sessionCourse, string programTitle)
        {
            return _context.Bills.SingleOrDefault(bi => bi.PermanentCode == permanentCode
                && bi.YearStudy == yearCourse && bi.SessionStudy == sessionCourse && bi.ProgramTitle == programTitle);
        }

        public Bills? FindBill(string sessionStudy, string yearStudy, string permanentCode) =>
            _context.Bills.Find(sessionStudy, yearStudy, permanentCode);

        public void DeleteBill(Bills bill)
        {
            _context.Bills.Remove(bill);
            _context.SaveChanges();
        }


        /*UPDATE*/
        // 1 : facture mise à jour ; 0 : montant nul, facture supprimée. Une panne remonte au gestionnaire global.
        public int UpdateBill(Bills bill)
        {
            if (bill.Amount <= 0)
                _context.Bills.Remove(bill);   // la suppression n'était jamais enregistrée (SaveChanges manquant)
            else
                _context.Bills.Update(bill);

            _context.SaveChanges();
            return bill.Amount <= 0 ? 0 : 1;
        }

        public async Task<int> PayTheBill(BillToUpdateDto billToUpdate)
        {
            // Une facture par étudiant, session et année : sans l'année, Automne 2025 et Automne 2026 se confondaient
            var bill = await _context.Bills
                .FirstOrDefaultAsync(b => b.PermanentCode == billToUpdate.PermanentCode
                && b.SessionStudy == billToUpdate.SessionStudy && b.YearStudy == billToUpdate.YearStudy);

            if (bill == null)
                return 0;

            bill.AmountPaid = billToUpdate.AmountPaid;
            bill.DateOfPaiement = DateTime.UtcNow;   // moment du dernier paiement

            return await _context.SaveChangesAsync();
        }


        /*DELETE*/
    }
}
