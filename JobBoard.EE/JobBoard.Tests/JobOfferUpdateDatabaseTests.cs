using JobBoard.Common.Enums;
using JobBoard.Data;
using JobBoard.Data.Repository;
using JobBoard.Data.UnitOfWork;
using JobBoard.Domain.Entities;
using JobBoard.Dtos;
using JobBoard.Services;
using JobBoard.Services.Contracts;
using JobBoard.Tests.Support;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Data.Entity;
using System.Linq;
using System.Threading;

namespace JobBoard.Tests
{
    [TestClass]
    public class JobOfferUpdateDatabaseTests
    {
        private const int SimultaneousRounds = 10;

        private static readonly DateTime PublishedAt = new DateTime(2025, 1, 15, 8, 30, 0);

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
            _service = CreateService(_context);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _context?.Dispose();
        }

        [DataTestMethod]
        [DataRow(ContractType.FullTime)]
        [DataRow(ContractType.PartTime)]
        [DataRow(ContractType.Temporary)]
        [DataRow(ContractType.Internship)]
        [DataRow(ContractType.Contractor)]
        public void Toggle_ChangesOnlyIsActive_AndTogglingTwiceRestoresIt(ContractType contractType)
        {
            var id = AddOffer(contractType);
            var before = DateTime.UtcNow;

            Assert.AreEqual(false, _service.ToggleActive(id));

            var after = DateTime.UtcNow;
            var stored = ReadStored(id);
            Assert.IsFalse(stored.IsActive);
            AssertOriginalFields(stored, contractType);
            AssertSavedInUtc(stored.UpdatedAt, before, after);

            Assert.AreEqual(true, _service.ToggleActive(id));

            stored = ReadStored(id);
            Assert.IsTrue(stored.IsActive);
            AssertOriginalFields(stored, contractType);
        }

        [TestMethod]
        public void Toggle_OfMissingOffer_ReturnsNull_AndSavesNothing()
        {
            var id = AddOffer(ContractType.FullTime);

            Assert.IsNull(_service.ToggleActive(-1));

            AssertNothingSaved(id);
        }

        [TestMethod]
        public void Update_WithTheVersionThatWasRead_StoresEveryField_AndUtcUpdatedAt()
        {
            var id = AddOffer(ContractType.FullTime);
            var version = ReadVersion(id);
            var before = DateTime.UtcNow;

            var result = _service.Update(id, new JobOfferUpdateDto
            {
                Title = "Analista QA",
                Description = "Pruebas manuales",
                Location = "Medellín",
                Salary = 6000000.75m,
                ContractType = "Contractor",
                IsActive = false,
                RowVersion = version
            });

            var after = DateTime.UtcNow;
            Assert.AreEqual(JobOfferUpdateResult.Updated, result);

            var stored = ReadStored(id);
            Assert.AreEqual("Analista QA", stored.Title);
            Assert.AreEqual("Pruebas manuales", stored.Description);
            Assert.AreEqual("Medellín", stored.Location);
            Assert.AreEqual(6000000.75m, stored.Salary);
            Assert.AreEqual(ContractType.Contractor, stored.ContractType);
            Assert.IsFalse(stored.IsActive);
            Assert.AreEqual(PublishedAt, stored.PublishedAt);
            AssertSavedInUtc(stored.UpdatedAt, before, after);
        }

        [TestMethod]
        public void TwoPeopleEditing_TheSecondGetsConflict_AndKeepsTheFirstChanges_UntilReadingAgain()
        {
            var id = AddOffer(ContractType.FullTime);
            var anaVersion = ReadVersion(id);
            var luisVersion = ReadVersion(id);

            Assert.AreEqual(JobOfferUpdateResult.Updated, UpdateInNewRequest(id, Changes("Cambio de Ana", anaVersion)));
            Assert.AreEqual(JobOfferUpdateResult.Conflict, UpdateInNewRequest(id, Changes("Cambio de Luis", luisVersion)));
            Assert.AreEqual("Cambio de Ana", ReadStored(id).Title);

            luisVersion = ReadVersion(id);

            Assert.AreEqual(JobOfferUpdateResult.Updated, UpdateInNewRequest(id, Changes("Cambio de Luis", luisVersion)));
            Assert.AreEqual("Cambio de Luis", ReadStored(id).Title);
        }

        [TestMethod]
        public void Update_AfterAToggle_WithTheOldVersion_IsConflict_AndKeepsTheToggle()
        {
            var id = AddOffer(ContractType.FullTime);
            var oldVersion = ReadVersion(id);
            _service.ToggleActive(id);

            var result = UpdateInNewRequest(id, Changes("Cambio tardío", oldVersion));

            Assert.AreEqual(JobOfferUpdateResult.Conflict, result);
            var stored = ReadStored(id);
            Assert.IsFalse(stored.IsActive);
            AssertOriginalFields(stored, ContractType.FullTime);
        }

        [TestMethod]
        public void Update_OfMissingOffer_IsNotFound_AndSavesNothing()
        {
            var id = AddOffer(ContractType.FullTime);
            var version = ReadVersion(id);

            var result = _service.Update(-1, Changes("Cambio", version));

            Assert.AreEqual(JobOfferUpdateResult.NotFound, result);
            AssertNothingSaved(id);
        }

        [TestMethod]
        public void Update_WithoutVersion_IsConflict_AndSavesNothing()
        {
            var id = AddOffer(ContractType.FullTime);

            var result = _service.Update(id, Changes("Cambio", null));

            Assert.AreEqual(JobOfferUpdateResult.Conflict, result);
            AssertNothingSaved(id);
        }

        [TestMethod]
        public void SimultaneousUpdates_WithTheSameVersion_OneSucceeds_AndTheOtherGetsConflict()
        {
            for (var round = 1; round <= SimultaneousRounds; round++)
            {
                var id = AddOffer(ContractType.FullTime);
                var version = ReadVersion(id);
                var titles = new[] { "Cambio de Ana", "Cambio de Luis" };
                var results = new JobOfferUpdateResult[2];
                var errors = new Exception[2];

                // La barrera suelta los dos hilos a la vez para que los guardados se crucen.
                var start = new Barrier(2);
                var threads = Enumerable.Range(0, 2).Select(i => new Thread(() =>
                {
                    try
                    {
                        using (var context = new AppDbContext(_database.ConnectionString))
                        {
                            var service = CreateService(context);
                            start.SignalAndWait();
                            results[i] = service.Update(id, Changes(titles[i], version));
                        }
                    }
                    catch (Exception ex)
                    {
                        errors[i] = ex;
                    }
                })).ToArray();

                foreach (var thread in threads) thread.Start();
                foreach (var thread in threads) thread.Join();

                var error = errors.FirstOrDefault(x => x != null);
                Assert.IsNull(error, $"Ronda {round}: {error}");
                CollectionAssert.AreEquivalent(
                    new[] { JobOfferUpdateResult.Updated, JobOfferUpdateResult.Conflict }, results, $"Ronda {round}");

                var winner = titles[Array.IndexOf(results, JobOfferUpdateResult.Updated)];
                Assert.AreEqual(winner, ReadStored(id).Title, $"Ronda {round}");
            }
        }

        private static JobOfferService CreateService(AppDbContext context)
        {
            return new JobOfferService(new JobOfferRepository(context), new UnitOfWork(context), AppMapper.Create());
        }

        // Cada petición del navegador usa un contexto nuevo; reutilizar uno ocultaría el control de versión.
        private static byte[] ReadVersion(int id)
        {
            using (var context = new AppDbContext(_database.ConnectionString))
                return CreateService(context).Get(id).RowVersion;
        }

        private static JobOfferUpdateResult UpdateInNewRequest(int id, JobOfferUpdateDto changes)
        {
            using (var context = new AppDbContext(_database.ConnectionString))
                return CreateService(context).Update(id, changes);
        }

        private static JobOfferUpdateDto Changes(string title, byte[] version)
        {
            return new JobOfferUpdateDto
            {
                Title = title,
                Description = "Descripción nueva",
                Location = "Cali",
                Salary = 9000000m,
                ContractType = "PartTime",
                IsActive = true,
                RowVersion = version
            };
        }

        private static int AddOffer(ContractType contractType)
        {
            var offer = new JobOffer
            {
                Title = "Desarrollador .NET",
                Description = "Construcción de APIs",
                Location = "Bogotá",
                Salary = 12000000.50m,
                ContractType = contractType,
                PublishedAt = PublishedAt,
                IsActive = true
            };
            using (var context = new AppDbContext(_database.ConnectionString))
            {
                context.JobOffers.Add(offer);
                context.SaveChanges();
            }
            return offer.Id;
        }

        // Otro contexto obliga a leer de la base y no de la memoria de EF.
        private static JobOffer ReadStored(int id)
        {
            using (var context = new AppDbContext(_database.ConnectionString))
                return context.JobOffers.AsNoTracking().Single(x => x.Id == id);
        }

        private static void AssertOriginalFields(JobOffer stored, ContractType contractType)
        {
            Assert.AreEqual("Desarrollador .NET", stored.Title);
            Assert.AreEqual("Construcción de APIs", stored.Description);
            Assert.AreEqual("Bogotá", stored.Location);
            Assert.AreEqual(12000000.50m, stored.Salary);
            Assert.AreEqual(contractType, stored.ContractType);
            Assert.AreEqual(PublishedAt, stored.PublishedAt);
        }

        private static void AssertNothingSaved(int id)
        {
            var stored = ReadStored(id);
            Assert.IsTrue(stored.IsActive);
            Assert.IsNull(stored.UpdatedAt);
            AssertOriginalFields(stored, ContractType.FullTime);
        }

        // La columna guarda segundos enteros, por eso se admite un segundo de diferencia.
        private static void AssertSavedInUtc(DateTime? saved, DateTime before, DateTime after)
        {
            Assert.IsNotNull(saved, "No se guardó UpdatedAt.");
            Assert.IsTrue(saved >= before.AddSeconds(-1) && saved <= after.AddSeconds(1),
                $"Se guardó {saved:s} y la hora UTC era {before:s}.");
        }
    }
}
