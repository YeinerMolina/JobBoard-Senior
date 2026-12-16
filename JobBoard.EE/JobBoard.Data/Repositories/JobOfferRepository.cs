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

        public IEnumerable<JobOfferWithApplicationCount> List(bool onlyActive)
        {
            IQueryable<JobOffer> offers = _ctx.JobOffers;
            if (onlyActive) offers = offers.Where(x => x.IsActive);

            // Una sola consulta: SQL Server la resuelve como LEFT OUTER JOIN con COUNT sobre el índice
            // UX_JobApplications_JobOfferId_Email, y las ofertas sin postulaciones quedan en 0.
            return offers
                .GroupJoin(_ctx.JobApplications, offer => offer.Id, application => application.JobOfferId,
                    (offer, applications) => new JobOfferWithApplicationCount { Offer = offer, ApplicationCount = applications.Count() })
                .OrderByDescending(x => x.Offer.PublishedAt)
                .ToList();
        }

        public JobOffer Find(int id) => _ctx.JobOffers.Find(id);

        public bool HasApplications(int id) => _ctx.JobApplications.Any(x => x.JobOfferId == id);

        public void Add(JobOffer offer) => _ctx.JobOffers.Add(offer);

        public void Remove(JobOffer offer) => _ctx.JobOffers.Remove(offer);

        // EF compara la versión original con la de la base al guardar; sin esto compararía la recién leída y no la que vio el usuario.
        public void SetOriginalVersion(JobOffer offer, byte[] version) =>
            _ctx.Entry(offer).Property(x => x.RowVersion).OriginalValue = version;
    }
}
