using Moq;
using System.Collections.Generic;
using System.Globalization;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace JobBoard.Tests.Support
{
    internal static class QueryStringGet
    {
        public static ActionResult Send(Controller controller, string actionName, string queryString)
        {
            var context = new ControllerContext(new Mock<HttpContextBase>().Object, new RouteData(), controller);
            controller.ControllerContext = context;
            controller.ValueProvider = new NameValueCollectionValueProvider(HttpUtility.ParseQueryString(queryString), CultureInfo.InvariantCulture);

            var action = new ReflectedControllerDescriptor(controller.GetType()).FindAction(context, actionName);
            var parameters = new ParameterBinder().Bind(context, action);

            return (ActionResult)action.Execute(context, parameters);
        }

        // Usa el mismo enlace de parámetros de MVC, incluidos los valores por defecto de la acción.
        private class ParameterBinder : ControllerActionInvoker
        {
            public IDictionary<string, object> Bind(ControllerContext context, ActionDescriptor action) =>
                GetParameterValues(context, action);
        }
    }
}
