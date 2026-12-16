using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using JobBoard.Tests.Support;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Web.Mvc;
using System.Web.Script.Serialization;

namespace JobBoard.Tests
{
    [TestClass]
    public class JobApplicationFormTests
    {
        private Mock<IJobApplicationService> _service;
        private JobApplicationCreateDto _applied;

        [TestInitialize]
        public void Initialize()
        {
            _service = new Mock<IJobApplicationService>();
            _service.Setup(x => x.Apply(It.IsAny<JobApplicationCreateDto>()))
                .Callback<JobApplicationCreateDto>(dto => _applied = dto)
                .Returns(ApplyResult.Saved);
        }

        [DataTestMethod]
        [DataRow("", "Ingresa tu nombre.")]
        [DataRow("   ", "Ingresa tu nombre.")]
        [DataRow(null, "Ingresa tu nombre.")]
        public void EmptyName_IsRejected_WithMessageInThatField(string name, string message)
        {
            AssertOnlyFieldRejected("Name", name, message);
        }

        [TestMethod]
        public void NameLongerThan120_IsRejected()
        {
            AssertOnlyFieldRejected("Name", new string('a', 121), "El nombre no puede superar los 120 caracteres.");
        }

        [TestMethod]
        public void NameOf120_IsAccepted_AndServiceReceivesIt()
        {
            var values = ValidValues();
            values["Name"] = new string('a', 120);

            var response = ReadJson(ApplicationPost.Send(_service.Object, values));

            Assert.AreEqual(true, response["ok"]);
            Assert.AreEqual(new string('a', 120), _applied.Name);
        }

        [DataTestMethod]
        [DataRow("", "Ingresa tu correo.")]
        [DataRow("   ", "Ingresa tu correo.")]
        [DataRow("ana", "Ingresa un correo válido.")]
        [DataRow("ana@", "Ingresa un correo válido.")]
        [DataRow("@correo.com", "Ingresa un correo válido.")]
        [DataRow("ana@correo", "Ingresa un correo válido.")]
        [DataRow("ana perez@correo.com", "Ingresa un correo válido.")]
        [DataRow("ana@@correo.com", "Ingresa un correo válido.")]
        [DataRow("ana@correo..com", "Ingresa un correo válido.")]
        public void InvalidEmail_IsRejected_WithMessageInThatField(string email, string message)
        {
            AssertOnlyFieldRejected("Email", email, message);
        }

        [TestMethod]
        public void EmailLongerThan254_IsRejected()
        {
            AssertOnlyFieldRejected("Email", new string('a', 244) + "@correo.com", "El correo no puede superar los 254 caracteres.");
        }

        [TestMethod]
        public void ValidFormWithSpacesAround_AnswersSaved_AndServiceReceivesTheData()
        {
            var values = ValidValues();
            values["Name"] = "  Ana Pérez  ";
            values["Email"] = "  Ana@Correo.com  ";

            var response = ReadJson(ApplicationPost.Send(_service.Object, values));

            Assert.AreEqual(true, response["ok"]);
            Assert.AreEqual("Tu postulación se guardó correctamente.", response["message"]);
            Assert.AreEqual(7, _applied.JobOfferId);
            Assert.AreEqual("  Ana Pérez  ", _applied.Name);
            Assert.AreEqual("  Ana@Correo.com  ", _applied.Email);
        }

        [DataTestMethod]
        [DataRow(ApplyResult.AlreadyApplied, "Ya te habías postulado a esta oferta con este correo.")]
        [DataRow(ApplyResult.OfferUnavailable, "La oferta ya no está disponible.")]
        public void RejectedApplication_AnswersNotOk_WithClearMessage(ApplyResult result, string message)
        {
            _service.Setup(x => x.Apply(It.IsAny<JobApplicationCreateDto>())).Returns(result);

            var response = ReadJson(ApplicationPost.Send(_service.Object, ValidValues()));

            Assert.AreEqual(false, response["ok"]);
            Assert.AreEqual(message, response["message"]);
        }

        private void AssertOnlyFieldRejected(string field, string value, string message)
        {
            var values = ValidValues();
            values[field] = value;

            var response = ReadJson(ApplicationPost.Send(_service.Object, values));

            Assert.AreEqual(false, response["ok"]);
            var errors = (Dictionary<string, object>)response["errors"];
            Assert.AreEqual(field, errors.Keys.Single());
            Assert.AreEqual(message, errors[field]);
            _service.Verify(x => x.Apply(It.IsAny<JobApplicationCreateDto>()), Times.Never);
        }

        private static NameValueCollection ValidValues()
        {
            return new NameValueCollection
            {
                ["JobOfferId"] = "7",
                ["Name"] = "Ana Pérez",
                ["Email"] = "ana@correo.com"
            };
        }

        // Se serializa y se vuelve a leer para comprobar lo mismo que recibe el navegador.
        private static Dictionary<string, object> ReadJson(ActionResult result)
        {
            Assert.IsInstanceOfType(result, typeof(JsonResult));
            var serializer = new JavaScriptSerializer();
            return serializer.Deserialize<Dictionary<string, object>>(serializer.Serialize(((JsonResult)result).Data));
        }
    }
}
