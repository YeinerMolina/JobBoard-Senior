using JobBoard.Web.Models.ViewModels.Recruiter;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace JobBoard.Web.Filters
{
    public class ValidateJobOfferFormAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var controller = filterContext.Controller;
            var form = filterContext.ActionParameters.Values.OfType<JobOfferForm>().Single();

            if (IsContractTypeAltered(controller.ValueProvider, form))
            {
                filterContext.Result = new HttpStatusCodeResult(HttpStatusCode.BadRequest);
                return;
            }

            var modelState = controller.ViewData.ModelState;
            if (modelState.IsValid) return;

            if (filterContext.HttpContext.Request.IsAjaxRequest())
            {
                filterContext.Result = new JsonResult
                {
                    Data = new { ok = false, message = "Revise los campos marcados.", errors = GetFieldErrors(modelState) }
                };
                return;
            }

            controller.ViewData.Model = form;
            filterContext.Result = new ViewResult { ViewData = controller.ViewData, TempData = controller.TempData };
        }

        private static bool IsContractTypeAltered(IValueProvider valueProvider, JobOfferForm form)
        {
            // Se revisa el texto recibido porque el enlazador convierte "FullTime,PartTime" en 3.
            var posted = valueProvider.GetValue(nameof(JobOfferForm.ContractType))?.AttemptedValue;
            return posted != string.Empty && form.ContractTypeOptions.All(x => x.Value != posted);
        }

        private static Dictionary<string, string> GetFieldErrors(ModelStateDictionary modelState)
        {
            return modelState
                .Where(x => x.Value.Errors.Count > 0)
                .ToDictionary(x => x.Key, x => x.Value.Errors[0].ErrorMessage);
        }
    }
}
