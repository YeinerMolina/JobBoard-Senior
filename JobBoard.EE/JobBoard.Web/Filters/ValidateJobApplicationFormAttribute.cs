using System.Linq;
using System.Web.Mvc;

namespace JobBoard.Web.Filters
{
    public class ValidateJobApplicationFormAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var modelState = filterContext.Controller.ViewData.ModelState;
            if (modelState.IsValid) return;

            var errors = modelState
                .Where(x => x.Value.Errors.Count > 0)
                .ToDictionary(x => x.Key, x => x.Value.Errors[0].ErrorMessage);

            filterContext.Result = new JsonResult
            {
                Data = new { ok = false, message = "Revisa los campos marcados.", errors }
            };
        }
    }
}
