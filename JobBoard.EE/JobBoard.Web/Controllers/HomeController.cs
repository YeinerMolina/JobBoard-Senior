using AutoMapper;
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

        public ActionResult Index()
        {
            var items = _service.List();

            return View(_mapper.Map<IEnumerable<JobOfferListItem>>(items));
        }
    }
}