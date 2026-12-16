using JobBoard.Common.Enums;
using JobBoard.Domain.Entities;
using System.Collections.Generic;

namespace JobBoard.Data.Repository
{
    public interface IJobOfferRepository
    {
        IEnumerable<JobOfferWithApplicationCount> List(bool onlyActive);
        IEnumerable<JobOffer> SearchActive(string text, string location, ContractType? contractType, JobOfferSort sort, int skip, int take);
        int CountActive(string text, string location, ContractType? contractType);
        IEnumerable<string> ListActiveLocations();
        IEnumerable<ContractType> ListActiveContractTypes();
        JobOffer Find(int id);
        bool HasApplications(int id);
        void Add(JobOffer offer);
        void Remove(JobOffer offer);
        void SetOriginalVersion(JobOffer offer, byte[] version);
    }
}
