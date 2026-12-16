using JobBoard.Common.Enums;
using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using JobBoard.Tests.Support;
using JobBoard.Web.Models.ViewModels.Recruiter;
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
    public class JobOfferFormTests
    {
        private Mock<IJobOfferService> _service;
        private JobOfferCreateDto _created;

        [TestInitialize]
        public void Initialize()
        {
            _service = new Mock<IJobOfferService>();
            _service.Setup(x => x.Create(It.IsAny<JobOfferCreateDto>())).Callback<JobOfferCreateDto>(dto => _created = dto);
        }

        [DataTestMethod]
        [DataRow("Create", "99")]
        [DataRow("Create", "-1")]
        [DataRow("Create", "0")]
        [DataRow("Create", "abc")]
        [DataRow("Create", "FullTime,PartTime")]
        [DataRow("Create", null)]
        [DataRow("Edit", "99")]
        [DataRow("Edit", "-1")]
        [DataRow("Edit", "0")]
        [DataRow("Edit", "abc")]
        [DataRow("Edit", "FullTime,PartTime")]
        [DataRow("Edit", null)]
        public void AlteredContractType_IsBadRequest_AndNothingIsSaved(string action, string contractType)
        {
            var values = ValidValues();
            if (contractType == null) values.Remove("ContractType");
            else values["ContractType"] = contractType;

            var result = FormPost.Send(_service.Object, action, values, ajax: true);

            Assert.IsInstanceOfType(result, typeof(HttpStatusCodeResult));
            Assert.AreEqual(400, ((HttpStatusCodeResult)result).StatusCode);
            AssertNothingSaved();
        }

        [DataTestMethod]
        [DataRow("Create", "ContractType", "", "Seleccione un tipo de contrato.")]
        [DataRow("Create", "Title", "", "Ingrese el título.")]
        [DataRow("Create", "Title", "   ", "Ingrese el título.")]
        [DataRow("Create", "Location", "", "Ingrese la ubicación.")]
        [DataRow("Create", "Location", "   ", "Ingrese la ubicación.")]
        [DataRow("Create", "Description", "", "Ingrese la descripción.")]
        [DataRow("Create", "Description", "   ", "Ingrese la descripción.")]
        [DataRow("Edit", "ContractType", "", "Seleccione un tipo de contrato.")]
        [DataRow("Edit", "Title", "", "Ingrese el título.")]
        [DataRow("Edit", "Title", "   ", "Ingrese el título.")]
        [DataRow("Edit", "Location", "", "Ingrese la ubicación.")]
        [DataRow("Edit", "Location", "   ", "Ingrese la ubicación.")]
        [DataRow("Edit", "Description", "", "Ingrese la descripción.")]
        [DataRow("Edit", "Description", "   ", "Ingrese la descripción.")]
        public void EmptyField_IsRejected_WithMessageInThatField(string action, string field, string value, string message)
        {
            AssertOnlyFieldRejected(action, field, value, message);
        }

        [DataTestMethod]
        [DataRow("Create", "Title", 121, "El título no puede superar los 120 caracteres.")]
        [DataRow("Create", "Location", 121, "La ubicación no puede superar los 120 caracteres.")]
        [DataRow("Create", "Description", 4001, "La descripción no puede superar los 4000 caracteres.")]
        [DataRow("Edit", "Title", 121, "El título no puede superar los 120 caracteres.")]
        [DataRow("Edit", "Location", 121, "La ubicación no puede superar los 120 caracteres.")]
        [DataRow("Edit", "Description", 4001, "La descripción no puede superar los 4000 caracteres.")]
        public void TooLongField_IsRejected_WithMessageInThatField(string action, string field, int length, string message)
        {
            AssertOnlyFieldRejected(action, field, new string('a', length), message);
        }

        [DataTestMethod]
        [DataRow("Create")]
        [DataRow("Edit")]
        public void TextsAtMaximumLength_AreAccepted(string action)
        {
            var values = ValidValues();
            values["Title"] = new string('a', 120);
            values["Location"] = new string('a', 120);
            values["Description"] = new string('a', 4000);

            var response = ReadJson(FormPost.Send(_service.Object, action, values, ajax: true));

            Assert.AreEqual(true, response["ok"]);
        }

        [DataTestMethod]
        [DataRow("Create")]
        [DataRow("Edit")]
        public void InvalidFormWithoutAjax_ReturnsFormWithTypedValuesAndContractOptions(string action)
        {
            var values = ValidValues();
            values["Title"] = "";

            var result = FormPost.Send(_service.Object, action, values, ajax: false);

            Assert.IsInstanceOfType(result, typeof(ViewResult));
            var view = (ViewResult)result;
            Assert.AreEqual("Ingrese el título.", view.ViewData.ModelState["Title"].Errors[0].ErrorMessage);

            var form = (JobOfferForm)view.Model;
            Assert.AreEqual("Construcción de APIs", form.Description);
            Assert.AreEqual("Bogotá", form.Location);
            Assert.AreEqual(12000000m, form.Salary);
            Assert.AreEqual(ContractType.Internship, form.ContractType);
            Assert.IsFalse(form.IsActive);
            CollectionAssert.AreEqual(
                new[] { "Tiempo completo", "Medio tiempo", "Temporal", "Pasantía", "Contratista" },
                form.ContractTypeOptions.Select(x => x.Text).ToArray());
            AssertNothingSaved();
        }

        [DataTestMethod]
        [DataRow("1", "FullTime")]
        [DataRow("2", "PartTime")]
        [DataRow("3", "Temporary")]
        [DataRow("4", "Internship")]
        [DataRow("5", "Contractor")]
        public void CreateWithValidForm_AnswersOk_AndServiceReceivesTypedData(string contractType, string expectedContractType)
        {
            var values = ValidValues();
            values["ContractType"] = contractType;

            var response = ReadJson(FormPost.Send(_service.Object, "Create", values, ajax: true));

            Assert.AreEqual(true, response["ok"]);
            Assert.AreEqual("Desarrollador .NET", _created.Title);
            Assert.AreEqual("Construcción de APIs", _created.Description);
            Assert.AreEqual("Bogotá", _created.Location);
            Assert.AreEqual(12000000m, _created.Salary);
            Assert.AreEqual(expectedContractType, _created.ContractType);
            Assert.IsFalse(_created.IsActive);
        }

        private void AssertOnlyFieldRejected(string action, string field, string value, string message)
        {
            var values = ValidValues();
            values[field] = value;

            var response = ReadJson(FormPost.Send(_service.Object, action, values, ajax: true));

            Assert.AreEqual(false, response["ok"]);
            var errors = (Dictionary<string, object>)response["errors"];
            Assert.AreEqual(field, errors.Keys.Single());
            Assert.AreEqual(message, errors[field]);
            AssertNothingSaved();
        }

        private void AssertNothingSaved()
        {
            _service.Verify(x => x.Create(It.IsAny<JobOfferCreateDto>()), Times.Never);
        }

        // IsActive va en false porque el formulario lo trae en true: así se comprueba que llega lo enviado.
        private static NameValueCollection ValidValues()
        {
            return new NameValueCollection
            {
                ["Title"] = "Desarrollador .NET",
                ["Description"] = "Construcción de APIs",
                ["Location"] = "Bogotá",
                ["Salary"] = "12000000",
                ["ContractType"] = "4",
                ["IsActive"] = "false"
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
