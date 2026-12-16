using AutoMapper;
using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using JobBoard.Web.Filters;
using JobBoard.Web.Models.ViewModels.Candidate;
using System.Collections.Generic;
using System.Web.Mvc;

namespace JobBoard.Web.Controllers
{
    public class JobApplicationsController : Controller
    {
        private static readonly Dictionary<ApplyResult, string> Messages = new Dictionary<ApplyResult, string>
        {
            [ApplyResult.Saved] = "Tu postulación se guardó correctamente.",
            [ApplyResult.AlreadyApplied] = "Ya te habías postulado a esta oferta con este correo.",
            [ApplyResult.OfferUnavailable] = "La oferta ya no está disponible."
        };

        private readonly IJobApplicationService _service;
        private readonly IMapper _mapper;

        public JobApplicationsController(IJobApplicationService service, IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        [HttpPost, ValidateAntiForgeryToken, ValidateJobApplicationForm]
        public ActionResult Create(JobApplicationForm vm)
        {
            var result = _service.Apply(_mapper.Map<JobApplicationCreateDto>(vm));

            return Json(new { ok = result == ApplyResult.Saved, message = Messages[result] });
        }
    }
}
