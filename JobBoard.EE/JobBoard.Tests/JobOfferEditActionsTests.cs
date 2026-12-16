using JobBoard.Common.Enums;
using JobBoard.Data;
using JobBoard.Data.Repository;
using JobBoard.Data.UnitOfWork;
using JobBoard.Domain.Entities;
using JobBoard.Services;
using JobBoard.Tests.Support;
using JobBoard.Web.Models.ViewModels.Recruiter;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using System.Web.Script.Serialization;

namespace JobBoard.Tests
{
    [TestClass]
    public class JobOfferEditActionsTests
    {
        private const string ConflictMessage =
            "Otra persona modificó esta oferta mientras usted la editaba. Recargue los datos para ver los cambios.";

        private static TestDatabase _database;

        private AppDbContext _context;
        private JobOfferService _service;

        [ClassInitialize]
        public static void CreateDatabase(TestContext testContext)
        {
            _database = new TestDatabase();
            _database.Create();
        }

        [ClassCleanup(ClassCleanupBehavior.EndOfClass)]
        public static void DropDatabase()
        {
            _database?.Drop();
        }

        [TestInitialize]
        public void Initialize()
        {
            _context = new AppDbContext(_database.ConnectionString);
            _context.Database.ExecuteSqlCommand("DELETE FROM dbo.JobOffers");
            _service = new JobOfferService(new JobOfferRepository(_context), new UnitOfWork(_context), AppMapper.Create());
        }

        [TestCleanup]
        public void Cleanup()
        {
            _context?.Dispose();
        }

        [TestMethod]
        public void EditWithConflict_ByAjax_AnswersConflict_AndKeepsTheStoredOffer()
        {
            var offer = AddOffer();
            var values = EditValues(StaleVersion(offer));

            var response = ReadJson(FormPost.Send(_service, "Edit", values, ajax: true, id: offer.Id));

            Assert.AreEqual(false, response["ok"]);
            Assert.AreEqual(true, response["conflict"]);
            Assert.AreEqual(ConflictMessage, response["message"]);
            Assert.AreEqual("Desarrollador .NET", ReadStored(offer.Id).Title);
        }

        [TestMethod]
        public void EditWithConflict_WithoutAjax_ReturnsFormWithTypedValuesAndMessage()
        {
            var offer = AddOffer();
            var values = EditValues(StaleVersion(offer));

            var result = FormPost.Send(_service, "Edit", values, ajax: false, id: offer.Id);

            Assert.IsInstanceOfType(result, typeof(ViewResult));
            var view = (ViewResult)result;
            Assert.AreEqual(ConflictMessage, view.ViewData["ConflictMessage"]);

            var form = (JobOfferForm)view.Model;
            Assert.AreEqual("Analista QA", form.Title);
            Assert.AreEqual("Pruebas manuales", form.Description);
            Assert.AreEqual("Medellín", form.Location);
            Assert.AreEqual(6000000m, form.Salary);
            Assert.AreEqual(ContractType.Temporary, form.ContractType);
            Assert.IsFalse(form.IsActive);
            Assert.AreEqual("Desarrollador .NET", ReadStored(offer.Id).Title);
        }

        [TestMethod]
        public void EditOfMissingOffer_ByAjax_AnswersThatItNoLongerExists()
        {
            var offer = AddOffer();
            var values = EditValues(Convert.ToBase64String(offer.RowVersion));

            var response = ReadJson(FormPost.Send(_service, "Edit", values, ajax: true, id: -1));

            Assert.AreEqual(false, response["ok"]);
            Assert.AreEqual("La oferta ya no existe.", response["message"]);
        }

        [TestMethod]
        public void EditOfMissingOffer_WithoutAjax_IsNotFound()
        {
            var offer = AddOffer();
            var values = EditValues(Convert.ToBase64String(offer.RowVersion));

            var result = FormPost.Send(_service, "Edit", values, ajax: false, id: -1);

            Assert.IsInstanceOfType(result, typeof(HttpStatusCodeResult));
            Assert.AreEqual(404, ((HttpStatusCodeResult)result).StatusCode);
        }

        [DataTestMethod]
        [DataRow("//////////8=")]
        [DataRow("AQID")]
        [DataRow("no-es-base64")]
        [DataRow("")]
        public void EditWithAlteredVersion_IsTreatedAsConflict(string version)
        {
            var offer = AddOffer();

            var response = ReadJson(FormPost.Send(_service, "Edit", EditValues(version), ajax: true, id: offer.Id));

            Assert.AreEqual(false, response["ok"]);
            Assert.AreEqual(true, response["conflict"]);
            Assert.AreEqual("Desarrollador .NET", ReadStored(offer.Id).Title);
        }

        [TestMethod]
        public void Toggle_AnswersTheStoredState()
        {
            var offer = AddOffer();

            var first = ReadJson(FormPost.Send(_service, "Toggle", new NameValueCollection(), ajax: true, id: offer.Id));

            Assert.AreEqual(true, first["ok"]);
            Assert.AreEqual(false, first["active"]);
            Assert.IsFalse(ReadStored(offer.Id).IsActive);

            var second = ReadJson(FormPost.Send(_service, "Toggle", new NameValueCollection(), ajax: true, id: offer.Id));

            Assert.AreEqual(true, second["ok"]);
            Assert.AreEqual(true, second["active"]);
            Assert.IsTrue(ReadStored(offer.Id).IsActive);
        }

        [TestMethod]
        public void Toggle_OfMissingOffer_AnswersNotOk()
        {
            var response = ReadJson(FormPost.Send(_service, "Toggle", new NameValueCollection(), ajax: true, id: -1));

            Assert.AreEqual(false, response["ok"]);
            Assert.AreEqual("Oferta no encontrada", response["message"]);
        }

        // Se guarda con otro contexto para que el servicio lea de la base, como en una petición nueva.
        private static JobOffer AddOffer()
        {
            var offer = new JobOffer
            {
                Title = "Desarrollador .NET",
                Description = "Construcción de APIs",
                Location = "Bogotá",
                Salary = 12000000m,
                ContractType = ContractType.FullTime,
                PublishedAt = new DateTime(2025, 1, 15),
                IsActive = true
            };
            using (var context = new AppDbContext(_database.ConnectionString))
            {
                context.JobOffers.Add(offer);
                context.SaveChanges();
            }
            return offer;
        }

        // Se lee la versión y luego otra persona cambia el estado, como si el formulario hubiera quedado abierto.
        private static string StaleVersion(JobOffer offer)
        {
            var version = Convert.ToBase64String(offer.RowVersion);
            using (var context = new AppDbContext(_database.ConnectionString))
            {
                var stored = context.JobOffers.Single(x => x.Id == offer.Id);
                stored.IsActive = false;
                context.SaveChanges();
            }
            return version;
        }

        // Otro contexto obliga a leer de la base y no de la memoria de EF.
        private static JobOffer ReadStored(int id)
        {
            using (var context = new AppDbContext(_database.ConnectionString))
                return context.JobOffers.AsNoTracking().Single(x => x.Id == id);
        }

        private static NameValueCollection EditValues(string version)
        {
            return new NameValueCollection
            {
                ["Title"] = "Analista QA",
                ["Description"] = "Pruebas manuales",
                ["Location"] = "Medellín",
                ["Salary"] = "6000000",
                ["ContractType"] = "3",
                ["IsActive"] = "false",
                ["RowVersion"] = version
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
