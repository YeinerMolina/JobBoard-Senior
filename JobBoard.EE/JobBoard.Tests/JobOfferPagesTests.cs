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
    }
}
