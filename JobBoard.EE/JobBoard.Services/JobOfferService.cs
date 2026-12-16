using AutoMapper;
using JobBoard.Data;
using JobBoard.Data.Repository;
using JobBoard.Data.UnitOfWork;
using JobBoard.Domain.Entities;
using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using System;
using System.Collections.Generic;

namespace JobBoard.Services
{
    public class JobOfferService : IJobOfferService
    {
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
    }
}
