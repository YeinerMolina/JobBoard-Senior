using AutoMapper;
using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using JobBoard.Web.Models.ViewModels.Candidate;
using System.Collections.Generic;
using System.Web.Mvc;

namespace JobBoard.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IJobOfferService _service;
        private readonly IMapper _mapper;

        public HomeController(IJobOfferService service, IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        public ActionResult Index(string q, string loc, string contract, string sort, int page = 1)
        {
            var result = _service.SearchActive(new JobOfferSearchDto
            {
                Text = q,
                Location = loc,
                ContractType = contract,
                Sort = sort,
                Page = page
            });
            var filters = _service.GetActiveFilterOptions();

            return View(new JobOfferIndex
            {
                Text = q,
                Location = loc,
                Contract = result.ContractType,
                Sort = result.Sort,
                Page = result.Page,
                TotalPages = result.TotalPages,
                TotalCount = result.TotalCount,
                Items = _mapper.Map<IEnumerable<JobOfferListItem>>(result.Items),
                Locations = filters.Locations,
                ContractTypes = _mapper.Map<IEnumerable<ContractTypeOption>>(filters.ContractTypes)
            });
        }
    }
}
