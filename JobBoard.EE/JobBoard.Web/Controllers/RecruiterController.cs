using AutoMapper;
using JobBoard.Common.Enums;
using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using JobBoard.Web.Models.ViewModels.Recruiter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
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
            var vm = new JobOfferForm
            {
                ContractTypeOptions = GetContractTypeOptions()
            };
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(JobOfferForm vm)
        {
            if (IsContractTypeAltered())
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            if (!ModelState.IsValid)
            {
                if (Request.IsAjaxRequest())
                    return Json(new { ok = false, message = "Revise los campos marcados.", errors = GetFieldErrors() });
                vm.ContractTypeOptions = GetContractTypeOptions();
                return View(vm);
            }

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

            var vm = _mapper.Map<JobOfferForm>(response);
            vm.ContractTypeOptions = GetContractTypeOptions(vm.ContractType);
            ViewBag.Id = id;
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(int id, JobOfferForm vm)
        {
            if (IsContractTypeAltered())
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            if (!ModelState.IsValid)
            {
                if (Request.IsAjaxRequest())
                    return Json(new { ok = false, message = "Datos inválidos" });
                vm.ContractTypeOptions = GetContractTypeOptions(vm.ContractType);
                ViewBag.Id = id;
                return View(vm);
            }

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

        private bool IsContractTypeAltered()
        {
            // Se revisa el texto recibido porque el enlazador convierte "FullTime,PartTime" en 3.
            var posted = ValueProvider.GetValue(nameof(JobOfferForm.ContractType))?.AttemptedValue;
            return posted != string.Empty && GetContractTypeOptions().All(x => x.Value != posted);
        }

        private Dictionary<string, string> GetFieldErrors()
        {
            return ModelState
                .Where(x => x.Value.Errors.Count > 0)
                .ToDictionary(x => x.Key, x => x.Value.Errors[0].ErrorMessage);
        }

        private static IEnumerable<SelectListItem> GetContractTypeOptions(ContractType? selected = null, bool includeUndefined = false)
        {
            var all = Enum.GetValues(typeof(ContractType)).Cast<ContractType>();
            if (!includeUndefined) all = all.Where(x => x != ContractType.Undefined);

            return all.Select(x => new SelectListItem
            {
                Text = x.GetDisplayName(),
                Value = ((int)x).ToString(),
                Selected = selected.HasValue && x == selected.Value
            });
        }
    }
}