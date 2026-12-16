using JobBoard.Data.Repository;
using JobBoard.Data.UnitOfWork;
using JobBoard.Domain.Entities;
using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using System;

namespace JobBoard.Services
{
    public class JobApplicationService : IJobApplicationService
    {
        private readonly IJobOfferRepository _offers;
        private readonly IJobApplicationRepository _applications;
        private readonly IUnitOfWork _uow;

        public JobApplicationService(IJobOfferRepository offers, IJobApplicationRepository applications, IUnitOfWork uow)
        {
            _offers = offers;
            _applications = applications;
            _uow = uow;
        }

        public ApplyResult Apply(JobApplicationCreateDto dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();

            var offer = _offers.Find(dto.JobOfferId);
            if (offer == null || !offer.IsActive) return ApplyResult.OfferUnavailable;

            if (_applications.Exists(dto.JobOfferId, email)) return ApplyResult.AlreadyApplied;

            _applications.Add(new JobApplication
            {
                JobOfferId = dto.JobOfferId,
                Name = dto.Name.Trim(),
                Email = email,
                AppliedAt = DateTime.UtcNow
            });

            try
            {
                _uow.SaveChanges();
            }
            catch (UniqueConstraintException)
            {
                // Otra solicitud con el mismo correo se guardó entre la consulta anterior y este guardado.
                return ApplyResult.AlreadyApplied;
            }

            return ApplyResult.Saved;
        }
    }
}
