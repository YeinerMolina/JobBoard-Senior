using JobBoard.Domain.Entities;
using System.Collections.Generic;
using System.Linq;

namespace JobBoard.Data.Repository
{
    public class JobOfferRepository : IJobOfferRepository
    {
        private readonly AppDbContext _ctx;

        public JobOfferRepository(AppDbContext ctx)
        {
            _ctx = ctx;
        }

        public IEnumerable<JobOffer> List(bool onlyActive)
        {
            IQueryable<JobOffer> offers = _ctx.JobOffers;
            if (onlyActive) offers = offers.Where(x => x.IsActive);
            return offers.OrderByDescending(x => x.PublishedAt).ToList();
        }

        public JobOffer Find(int id) => _ctx.JobOffers.Find(id);

        public void Add(JobOffer offer) => _ctx.JobOffers.Add(offer);

        public void Remove(JobOffer offer) => _ctx.JobOffers.Remove(offer);

        // EF compara la versión original con la de la base al guardar; sin esto compararía la recién leída y no la que vio el usuario.
        public void SetOriginalVersion(JobOffer offer, byte[] version) =>
            _ctx.Entry(offer).Property(x => x.RowVersion).OriginalValue = version;
    }
}
