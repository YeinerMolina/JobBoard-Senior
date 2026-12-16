using AutoMapper;
using JobBoard.Data;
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
            var result = _service.Update(id, _mapper.Map<JobOfferUpdateDto>(vm));

            if (result == JobOfferUpdateResult.NotFound)
            {
                if (Request.IsAjaxRequest())
                    return Json(new { ok = false, message = "La oferta ya no existe." });

                return HttpNotFound();
            }

            if (result == JobOfferUpdateResult.Conflict)
            {
                const string message = "Otra persona modificó esta oferta mientras usted la editaba. Recargue los datos para ver los cambios.";

                if (Request.IsAjaxRequest())
                    return Json(new { ok = false, conflict = true, message });

                ViewBag.ConflictMessage = message;
                return View(vm);
            }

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
            bool? active;
            try
            {
                active = _service.ToggleActive(id);
            }
            catch (ConcurrencyException)
            {
                return Json(new { ok = false, message = "Otra persona modificó esta oferta en este momento. Recargue la página e intente de nuevo." });
            }

            if (active == null) return Json(new { ok = false, message = "Oferta no encontrada" });

            return Json(new { ok = true, active = active.Value });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            switch (_service.Delete(id))
            {
                case DeleteResult.NotFound:
                    return Json(new { ok = false, message = "La oferta ya no existe." });
                case DeleteResult.HasApplications:
                    return Json(new { ok = false, message = "No se puede eliminar una oferta con postulaciones. Puede desactivarla." });
                default:
                    return Json(new { ok = true, id, message = "Oferta eliminada" });
            }
        }
    }
}