using Microsoft.EntityFrameworkCore;
using MyUAAcademiaB.Data;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Interfaces;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Repository
{
    public class ContractRepository : IContractInterface
    {
        private readonly DataContext _context;
        public ContractRepository(DataContext context)
        {
            _context = context;
        }

        public int? NextContractSequence(string prefix)
        {
            var sequences = _context.Contracts
                .Where(c => c.Code.StartsWith(prefix) && c.Code.Length == prefix.Length + 3)
                .Select(c => c.Code.Substring(prefix.Length))
                .AsEnumerable()
                .Select(s => int.TryParse(s, out var n) ? n : (int?)null)
                .Where(n => n.HasValue)
                .Select(n => n!.Value)
                .ToList();

            var next = sequences.Count == 0 ? 100 : sequences.Max() + 1;
            return next > 999 ? null : next;
        }


        /*BOOL*/


        //CREATE
        public Contracts CreateContract(Contracts contractToCreate)
        {
            _context.Add(contractToCreate);
            _context.SaveChanges();
            return contractToCreate;
        }


        //READ
        public Contracts? GetContract(string code)
        {
            return _context.Contracts.FirstOrDefault(c => c.Code == code);
        }

        public ICollection<Contracts> GetContracts()
        {
            return [.. _context.Contracts.OrderBy(p => p.Code)];
        }


        //UPDATE



        //DELETE
    }
}
