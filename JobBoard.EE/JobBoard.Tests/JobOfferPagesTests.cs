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
            _service.Setup(x => x.SearchActive(It.IsAny<JobOfferSearchDto>())).Returns(new JobOfferSearchResultDto
            {
                Items = new[] { new JobOfferListDto { Id = 1, ContractType = contractType } }
            });
            _service.Setup(x => x.GetActiveFilterOptions()).Returns(new JobOfferFilterOptionsDto
            {
                Locations = new string[0],
                ContractTypes = new[] { contractType }
            });

            var view = (ViewResult)new HomeController(_service.Object, AppMapper.Create()).Index(null, null, null, null);

            var model = (JobOfferIndex)view.Model;
            Assert.AreEqual(expectedName, model.Items.Single().ContractTypeName);
            Assert.AreEqual(expectedName, model.ContractTypes.Single().Name);
            Assert.AreEqual(contractType, model.ContractTypes.Single().Value);
        }

        [TestMethod]
        public void CandidateListing_BindsTheSearchFromTheQueryString_AndKeepsItForTheView()
        {
            _service.Setup(x => x.SearchActive(It.Is<JobOfferSearchDto>(s =>
                    s.Text == "angular" && s.Location == "Bogotá" && s.ContractType == "FullTime" && s.Sort == "salary_asc" && s.Page == 2)))
                .Returns(new JobOfferSearchResultDto
                {
                    Items = new[] { new JobOfferListDto { Id = 5, Title = "Frontend", ContractType = "FullTime" } },
                    TotalCount = 15,
                    Page = 2,
                    TotalPages = 2,
                    Sort = "salary_asc",
                    ContractType = "FullTime"
                });
            _service.Setup(x => x.GetActiveFilterOptions()).Returns(new JobOfferFilterOptionsDto
            {
                Locations = new[] { "Bogotá", "Cali" },
                ContractTypes = new[] { "FullTime" }
            });

            var view = (ViewResult)QueryStringGet.Send(new HomeController(_service.Object, AppMapper.Create()), "Index",
                "q=angular&loc=Bogot%C3%A1&contract=FullTime&sort=salary_asc&page=2");

            var model = (JobOfferIndex)view.Model;
            Assert.AreEqual("angular", model.Text);
            Assert.AreEqual("Bogotá", model.Location);
            Assert.AreEqual("FullTime", model.Contract);
            Assert.AreEqual("salary_asc", model.Sort);
            Assert.AreEqual(2, model.Page);
            Assert.AreEqual(2, model.TotalPages);
            Assert.AreEqual(15, model.TotalCount);
            CollectionAssert.AreEqual(new[] { "Frontend" }, model.Items.Select(x => x.Title).ToArray());
            CollectionAssert.AreEqual(new[] { "Bogotá", "Cali" }, model.Locations.ToArray());
        }

        [TestMethod]
        public void CandidateListing_WithoutQueryString_AsksForTheFirstPage()
        {
            _service.Setup(x => x.SearchActive(It.Is<JobOfferSearchDto>(s =>
                    s.Text == null && s.Location == null && s.ContractType == null && s.Sort == null && s.Page == 1)))
                .Returns(new JobOfferSearchResultDto { Items = new JobOfferListDto[0], Page = 1, TotalPages = 1, Sort = "date_desc" });
            _service.Setup(x => x.GetActiveFilterOptions()).Returns(new JobOfferFilterOptionsDto
            {
                Locations = new string[0],
                ContractTypes = new string[0]
            });

            var view = (ViewResult)QueryStringGet.Send(new HomeController(_service.Object, AppMapper.Create()), "Index", "");

            var model = (JobOfferIndex)view.Model;
            Assert.AreEqual(1, model.Page);
            Assert.AreEqual("date_desc", model.Sort);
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
