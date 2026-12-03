using Microsoft.AspNetCore.Mvc;
using MyUAAcademiaB.Dto;
using MyUAAcademiaB.Models;

namespace MyUAAcademiaB.Interfaces
{
    public interface IContractInterface
    {
        int? NextContractSequence(string prefix);

        /*BOOL*/


        //CREATE
        Contracts CreateContract(Contracts contractToCreate);



        //READ
        ICollection<Contracts> GetContracts();
        Contracts? GetContract(string code);


        //UPDATE



        //DELETE
    }
}
