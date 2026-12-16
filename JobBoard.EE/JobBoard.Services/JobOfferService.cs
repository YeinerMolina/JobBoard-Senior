using AutoMapper;
using JobBoard.Common.Enums;
using JobBoard.Data;
using JobBoard.Data.Repository;
using JobBoard.Data.UnitOfWork;
using JobBoard.Domain.Entities;
using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;

namespace JobBoard.Services
{
    public class JobOfferService : IJobOfferService
    {
        public const int CandidatePageSize = 12;
        public const string DefaultSort = "date_desc";

        private static readonly Dictionary<string, JobOfferSort> SortOptions = new Dictionary<string, JobOfferSort>
        {
            ["date_desc"] = JobOfferSort.DateDesc,
            ["date_asc"] = JobOfferSort.DateAsc,
            ["salary_desc"] = JobOfferSort.SalaryDesc,
            ["salary_asc"] = JobOfferSort.SalaryAsc
        };

        private readonly IJobOfferRepository _repository;
        private readonly IUnitOfWork _uow;
        private readonly IMapper _mapper;

        public JobOfferService(IJobOfferRepository repository, IUnitOfWork uow, IMapper mapper)
        {
            _repository = repository;
            _uow = uow;
            _mapper = mapper;
        }

        public IEnumerable<JobOfferListDto> List(bool onlyActive = true)
        {
            var offers = _repository.List(onlyActive);
            return _mapper.Map<IEnumerable<JobOfferListDto>>(offers);
        }

        /// <summary>
        /// Un orden desconocido usa el de fecha más reciente, un contrato desconocido no filtra
        /// y una página fuera de rango se lleva a la primera o a la última.
        /// </summary>
        public JobOfferSearchResultDto SearchActive(JobOfferSearchDto search)
        {
            var text = Clean(search.Text);
            var location = Clean(search.Location);
            var contractType = ParseContractType(search.ContractType);
            var sort = search.Sort != null && SortOptions.ContainsKey(search.Sort) ? search.Sort : DefaultSort;

            var totalCount = _repository.CountActive(text, location, contractType);
            var totalPages = Math.Max(1, (totalCount + CandidatePageSize - 1) / CandidatePageSize);
            var page = Math.Min(Math.Max(search.Page, 1), totalPages);

            var offers = _repository.SearchActive(text, location, contractType, SortOptions[sort],
                (page - 1) * CandidatePageSize, CandidatePageSize);

            return new JobOfferSearchResultDto
            {
                Items = _mapper.Map<IEnumerable<JobOfferListDto>>(offers),
                TotalCount = totalCount,
                Page = page,
                TotalPages = totalPages,
                Sort = sort,
                ContractType = contractType?.ToString()
            };
        }

        public JobOfferFilterOptionsDto GetActiveFilterOptions()
        {
            return new JobOfferFilterOptionsDto
            {
                Locations = _repository.ListActiveLocations(),
                ContractTypes = _repository.ListActiveContractTypes().Select(x => x.ToString()).ToList()
            };
        }

        public JobOfferListDto Get(int id)
        {
            var e = _repository.Find(id);
            return e == null ? null : _mapper.Map<JobOfferListDto>(e);
        }

        public JobOfferListDto Create(JobOfferCreateDto dto)
        {
            var e = _mapper.Map<JobOffer>(dto);
            if (e.PublishedAt == default) e.PublishedAt = DateTime.UtcNow;
            _repository.Add(e);
            _uow.SaveChanges();
            return _mapper.Map<JobOfferListDto>(e);
        }

        public JobOfferUpdateResult Update(int id, JobOfferUpdateDto dto)
        {
            var offer = _repository.Find(id);
            if (offer == null) return JobOfferUpdateResult.NotFound;
            if (dto.RowVersion == null) return JobOfferUpdateResult.Conflict;

            _mapper.Map(dto, offer);
            offer.UpdatedAt = DateTime.UtcNow;
            _repository.SetOriginalVersion(offer, dto.RowVersion);

            try
            {
                _uow.SaveChanges();
            }
            catch (ConcurrencyException)
            {
                return JobOfferUpdateResult.Conflict;
            }

            return JobOfferUpdateResult.Updated;
        }

        /// <summary>
        /// Lanza ConcurrencyException si otra persona cambió o eliminó la oferta entre la lectura y el guardado.
        /// </summary>
        public bool? ToggleActive(int id)
        {
            var offer = _repository.Find(id);
            if (offer == null) return null;

            offer.IsActive = !offer.IsActive;
            offer.UpdatedAt = DateTime.UtcNow;
            _uow.SaveChanges();

            return offer.IsActive;
        }

        public DeleteResult Delete(int id)
        {
            var e = _repository.Find(id);
            if (e == null) return DeleteResult.NotFound;

            // Borrarla perdería las postulaciones recibidas; el reclutador puede desactivarla en su lugar.
            if (_repository.HasApplications(id)) return DeleteResult.HasApplications;

            _repository.Remove(e);
            _uow.SaveChanges();
            return DeleteResult.Deleted;
        }

        private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // Se compara con los nombres porque Enum.TryParse también acepta números y combinaciones como "FullTime,PartTime".
        private static ContractType? ParseContractType(string value)
        {
            var name = Enum.GetNames(typeof(ContractType))
                .FirstOrDefault(x => string.Equals(x, Clean(value), StringComparison.OrdinalIgnoreCase));

            return name == null ? (ContractType?)null : (ContractType)Enum.Parse(typeof(ContractType), name);
        }
    }
}
