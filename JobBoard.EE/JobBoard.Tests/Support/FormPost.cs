using JobBoard.Services.Contracts;
using JobBoard.Web.Controllers;
using JobBoard.Web.Models.ViewModels.Recruiter;
using Moq;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace JobBoard.Tests.Support
{
    internal static class FormPost
    {
        public static ActionResult Send(IJobOfferService service, string actionName, NameValueCollection values, bool ajax, int id = 1)
        {
            var controller = new RecruiterController(service, AppMapper.Create());
            var context = new ControllerContext(CreateHttpContext(values, ajax), new RouteData(), controller);
            controller.ControllerContext = context;
            controller.ValueProvider = new NameValueCollectionValueProvider(values, CultureInfo.GetCultureInfo("es-CO"));

            var form = new DefaultModelBinder().BindModel(context, new ModelBindingContext
            {
                ModelMetadata = ModelMetadataProviders.Current.GetMetadataForType(null, typeof(JobOfferForm)),
                ModelState = controller.ModelState,
                ValueProvider = controller.ValueProvider
            });

            var action = new ReflectedControllerDescriptor(typeof(RecruiterController)).FindAction(context, actionName);
            var parameters = new Dictionary<string, object> { ["id"] = id, ["vm"] = form };

            // Los filtros se leen de la acción: si alguien quita la validación, las pruebas fallan.
            var executing = new ActionExecutingContext(context, action, parameters);
            foreach (var filter in action.GetFilterAttributes(true).OfType<ActionFilterAttribute>())
                filter.OnActionExecuting(executing);

            return executing.Result ?? (ActionResult)action.Execute(context, parameters);
        }

        private static HttpContextBase CreateHttpContext(NameValueCollection values, bool ajax)
        {
            var headers = new NameValueCollection();
            if (ajax) headers["X-Requested-With"] = "XMLHttpRequest";

            var request = new Mock<HttpRequestBase>();
            request.Setup(x => x.HttpMethod).Returns("POST");
            request.Setup(x => x.Headers).Returns(headers);
            request.Setup(x => x.Form).Returns(values);
            request.Setup(x => x.QueryString).Returns(new NameValueCollection());

            var context = new Mock<HttpContextBase>();
            context.Setup(x => x.Request).Returns(request.Object);
            return context.Object;
        }
    }
}
