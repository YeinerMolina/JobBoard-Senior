using AutoMapper;
using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using JobBoard.Web.Filters;
using JobBoard.Web.Models.ViewModels.Recruiter;
using System.Collections.Generic;
using System.Web.Mvc;

namespace JobBoard.Web.Controllers
{
    public class RecruiterController : Controller
    {
        private readonly IJobOfferService _service;
        private readonly IMapper _mapper;

        public RecruiterController(IJobOfferService service, IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        public ActionResult Index()
        {
            var items = _service.List(onlyActive: false);

            return View(_mapper.Map<IEnumerable<JobOfferAdminListItem>>(items));
        }

        public ActionResult Create()
        {
            return View(new JobOfferForm());
        }

        [HttpPost, ValidateAntiForgeryToken, ValidateJobOfferForm]
        public ActionResult Create(JobOfferForm vm)
        {
            _service.Create(_mapper.Map<JobOfferCreateDto>(vm));

            if (Request.IsAjaxRequest())
                return Json(new { ok = true, message = "Oferta creada" });

            TempData["Toast"] = "Oferta creada";
            return RedirectToAction("Index");
        }

        public ActionResult Edit(int id)
        {
            var response = _service.Get(id);
            if (response == null) return HttpNotFound();

            return View(_mapper.Map<JobOfferForm>(response));
        }

        [HttpPost, ValidateAntiForgeryToken, ValidateJobOfferForm]
        public ActionResult Edit(int id, JobOfferForm vm)
        {
            //

            if (Request.IsAjaxRequest())
            {
                TempData["Toast"] = "Oferta actualizada";

                return Json(new { ok = true, message = "Oferta actualizada" });
            }

            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Toggle(int id)
        {
            var dto = _service.Get(id);
            if (dto == null) return Json(new { ok = false, message = "Oferta no encontrada" });

            var newActive = !dto.IsActive;

            return Json(new { ok = true, active = newActive });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var dto = _service.Get(id);
            if (dto == null)
                return Json(new { ok = false, message = "La oferta ya no existe." });

            _service.Delete(id);

            return Json(new { ok = true, id, message = "Oferta eliminada" });
        }
    }
}