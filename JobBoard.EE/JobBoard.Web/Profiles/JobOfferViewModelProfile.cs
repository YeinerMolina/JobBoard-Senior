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

            CreateMap<JobOfferListDto, JobOfferForm>()
                .ForMember(d => d.ContractType, o => o.MapFrom(s => Enum.Parse(typeof(ContractType), s.ContractType, true)))
                .ForMember(d => d.ContractTypeOptions, o => o.Ignore());

            CreateMap<JobOfferListDto, JobOfferAdminListItem>();

            CreateMap<JobOfferListDto, JobOfferListItem>()
                .ForMember(d => d.ContractTypeName, o => o.MapFrom(s => GetContractTypeName(s.ContractType)));
        }

        private static string GetContractTypeName(string contractType)
        {
            return Enum.TryParse(contractType, out ContractType type) ? type.GetDisplayName() : contractType;
        }
    }
}
