using JobBoard.Domain.Entities;
using System.Collections.Generic;

namespace JobBoard.Data.Repository
{
    public interface IJobOfferRepository
    {
        IEnumerable<JobOffer> List(bool onlyActive);
        JobOffer Find(int id);
        void Add(JobOffer offer);
        void Remove(JobOffer offer);
        void SetOriginalVersion(JobOffer offer, byte[] version);
    }
}
