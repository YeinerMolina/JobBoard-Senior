using JobBoard.Common.Enums;
using JobBoard.Domain.Entities;
using System.Collections.Generic;
using System.Data.Entity;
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

        public IEnumerable<JobOffer> SearchActive(string text, string location, ContractType? contractType, JobOfferSort sort, int skip, int take)
        {
            var offers = Sort(FilterActive(text, location, contractType), sort);

            // Con lambdas EF envía el salto y el tamaño como parámetros y SQL Server reutiliza el plan en todas las páginas.
            return offers.Skip(() => skip).Take(() => take).ToList();
        }

        public int CountActive(string text, string location, ContractType? contractType) =>
            FilterActive(text, location, contractType).Count();

        public IEnumerable<string> ListActiveLocations() =>
            _ctx.JobOffers.Where(x => x.IsActive).Select(x => x.Location).Distinct().OrderBy(x => x).ToList();

        public IEnumerable<ContractType> ListActiveContractTypes() =>
            _ctx.JobOffers.Where(x => x.IsActive).Select(x => x.ContractType).Distinct().ToList();

        public JobOffer Find(int id) => _ctx.JobOffers.Find(id);

        public bool HasApplications(int id) => _ctx.JobApplications.Any(x => x.JobOfferId == id);

        public void Add(JobOffer offer) => _ctx.JobOffers.Add(offer);

        public void Remove(JobOffer offer) => _ctx.JobOffers.Remove(offer);

        // EF compara la versión original con la de la base al guardar; sin esto compararía la recién leída y no la que vio el usuario.
        public void SetOriginalVersion(JobOffer offer, byte[] version) =>
            _ctx.Entry(offer).Property(x => x.RowVersion).OriginalValue = version;

        // Contains se traduce a LIKE con el texto como parámetro y los comodines escapados; la intercalación de la base ignora mayúsculas.
        private IQueryable<JobOffer> FilterActive(string text, string location, ContractType? contractType)
        {
            var offers = _ctx.JobOffers.Where(x => x.IsActive);

            if (text != null) offers = offers.Where(x => x.Title.Contains(text) || x.Description.Contains(text));
            if (location != null) offers = offers.Where(x => x.Location == location);
            if (contractType != null) offers = offers.Where(x => x.ContractType == contractType.Value);

            return offers;
        }

        // El Id desempata para que una oferta no se repita ni se pierda entre páginas cuando hay fechas o salarios iguales.
        private static IQueryable<JobOffer> Sort(IQueryable<JobOffer> offers, JobOfferSort sort)
        {
            switch (sort)
            {
                case JobOfferSort.DateAsc:
                    return offers.OrderBy(x => x.PublishedAt).ThenBy(x => x.Id);
                case JobOfferSort.SalaryDesc:
                    return offers.OrderByDescending(x => x.Salary).ThenByDescending(x => x.Id);
                case JobOfferSort.SalaryAsc:
                    return offers.OrderBy(x => x.Salary).ThenBy(x => x.Id);
                default:
                    return offers.OrderByDescending(x => x.PublishedAt).ThenByDescending(x => x.Id);
            }
        }
    }
}
