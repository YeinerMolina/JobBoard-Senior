using JobBoard.Common.Enums;
using JobBoard.Dtos;
using JobBoard.Services.Contracts;
using JobBoard.Tests.Support;
using JobBoard.Web.Controllers;
using JobBoard.Web.Models.ViewModels.Candidate;
using JobBoard.Web.Models.ViewModels.Recruiter;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Web.Script.Serialization;

namespace JobBoard.Tests
{
    [TestClass]
    public class JobOfferPagesTests
    {
        private readonly Mock<IJobOfferService> _service = new Mock<IJobOfferService>();

        [TestMethod]
        public void RecruiterListing_ShowsTheActiveStateOfEachOffer()
        {
            _service.Setup(x => x.List(false)).Returns(new[]
            {
                new JobOfferListDto { Id = 1, IsActive = true },
                new JobOfferListDto { Id = 2, IsActive = false },
                new JobOfferListDto { Id = 3, IsActive = true }
            });

            var view = (ViewResult)new RecruiterController(_service.Object, AppMapper.Create()).Index();

            var offers = (IEnumerable<JobOfferAdminListItem>)view.Model;
            CollectionAssert.AreEqual(new[] { true, false, true }, offers.Select(x => x.IsActive).ToArray());
        }

        [TestMethod]
        public void RecruiterListing_ShowsTheApplicationCountOfEachOffer()
        {
            _service.Setup(x => x.List(false)).Returns(new[]
            {
                new JobOfferListDto { Id = 1, ApplicationCount = 3 },
                new JobOfferListDto { Id = 2, ApplicationCount = 0 }
            });

            var view = (ViewResult)new RecruiterController(_service.Object, AppMapper.Create()).Index();

            var offers = (IEnumerable<JobOfferAdminListItem>)view.Model;
            CollectionAssert.AreEqual(new[] { 3, 0 }, offers.Select(x => x.ApplicationCount).ToArray());
        }

        [DataTestMethod]
        [DataRow("FullTime", "Tiempo completo")]
        [DataRow("PartTime", "Medio tiempo")]
        [DataRow("Temporary", "Temporal")]
        [DataRow("Internship", "Pasantía")]
        [DataRow("Contractor", "Contratista")]
        [DataRow("99", "99")]
        [DataRow("Freelance", "Freelance")]
        public void CandidateListing_ShowsContractInSpanish_AndKeepsUnknownValues(string contractType, string expectedName)
        {
            _service.Setup(x => x.List(true)).Returns(new[] { new JobOfferListDto { Id = 1, ContractType = contractType } });

            var view = (ViewResult)new HomeController(_service.Object, AppMapper.Create()).Index();

            var offers = (IEnumerable<JobOfferListItem>)view.Model;
            Assert.AreEqual(expectedName, offers.Single().ContractTypeName);
        }

        [TestMethod]
        public void EditPage_LoadsTheStoredOffer()
        {
            _service.Setup(x => x.Get(7)).Returns(new JobOfferListDto
            {
                Id = 7,
                Title = "Analista QA",
                Description = "Pruebas manuales",
                Location = "Medellín",
                Salary = 6000000m,
                ContractType = "Temporary",
                IsActive = false
            });

            var view = (ViewResult)new RecruiterController(_service.Object, AppMapper.Create()).Edit(7);

            var form = (JobOfferForm)view.Model;
            Assert.AreEqual(7, form.Id);
            Assert.AreEqual("Analista QA", form.Title);
            Assert.AreEqual("Pruebas manuales", form.Description);
            Assert.AreEqual("Medellín", form.Location);
            Assert.AreEqual(6000000m, form.Salary);
            Assert.AreEqual(ContractType.Temporary, form.ContractType);
            Assert.IsFalse(form.IsActive);
        }

        [TestMethod]
        public void EditPage_OfMissingOffer_IsNotFound()
        {
            var result = new RecruiterController(_service.Object, AppMapper.Create()).Edit(7);

            Assert.IsInstanceOfType(result, typeof(HttpStatusCodeResult));
            Assert.AreEqual(404, ((HttpStatusCodeResult)result).StatusCode);
        }

        [DataTestMethod]
        [DataRow(DeleteResult.HasApplications, false, "No se puede eliminar una oferta con postulaciones. Puede desactivarla.")]
        [DataRow(DeleteResult.NotFound, false, "La oferta ya no existe.")]
        [DataRow(DeleteResult.Deleted, true, "Oferta eliminada")]
        public void Delete_AnswersTheServiceResult(DeleteResult serviceResult, bool expectedOk, string expectedMessage)
        {
            _service.Setup(x => x.Delete(7)).Returns(serviceResult);

            var json = ReadJson(new RecruiterController(_service.Object, AppMapper.Create()).DeleteConfirmed(7));

            Assert.AreEqual(expectedOk, json["ok"]);
            Assert.AreEqual(expectedMessage, json["message"]);
            _service.Verify(x => x.Delete(7), Times.Once);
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
