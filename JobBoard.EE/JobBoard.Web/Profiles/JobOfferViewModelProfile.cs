using AutoMapper;
using JobBoard.Common.Enums;
using JobBoard.Dtos;
using JobBoard.Web.Models.ViewModels.Candidate;
using JobBoard.Web.Models.ViewModels.Recruiter;
using System;

namespace JobBoard.Web.Profiles
{
    public class JobOfferViewModelProfile : Profile
    {
        public JobOfferViewModelProfile()
        {
            CreateMap<JobOfferForm, JobOfferCreateDto>()
                .ForMember(d => d.ContractType, o => o.MapFrom(s => s.ContractType.ToString()));

            CreateMap<JobOfferForm, JobOfferUpdateDto>()
                .ForMember(d => d.ContractType, o => o.MapFrom(s => s.ContractType.ToString()))
                .ForMember(d => d.RowVersion, o => o.MapFrom(s => ParseRowVersion(s.RowVersion)));

            CreateMap<JobOfferListDto, JobOfferForm>()
                .ForMember(d => d.ContractType, o => o.MapFrom(s => Enum.Parse(typeof(ContractType), s.ContractType, true)))
                .ForMember(d => d.RowVersion, o => o.MapFrom(s => Convert.ToBase64String(s.RowVersion)))
                .ForMember(d => d.ContractTypeOptions, o => o.Ignore());

            CreateMap<JobOfferListDto, JobOfferAdminListItem>();

            CreateMap<JobApplicationForm, JobApplicationCreateDto>();

            CreateMap<JobOfferListDto, JobOfferListItem>()
                .ForMember(d => d.ContractTypeName, o => o.MapFrom(s => GetContractTypeName(s.ContractType)));

            CreateMap<string, ContractTypeOption>()
                .ForMember(d => d.Value, o => o.MapFrom(s => s))
                .ForMember(d => d.Name, o => o.MapFrom(s => GetContractTypeName(s)));
        }

        /// <summary>
        /// Devuelve null si el texto no es base64; el servicio trata la versión ausente como conflicto.
        /// </summary>
        private static byte[] ParseRowVersion(string rowVersion)
        {
            if (string.IsNullOrEmpty(rowVersion)) return null;

            try
            {
                return Convert.FromBase64String(rowVersion);
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private static string GetContractTypeName(string contractType)
        {
            return Enum.TryParse(contractType, out ContractType type) ? type.GetDisplayName() : contractType;
        }
    }
}
