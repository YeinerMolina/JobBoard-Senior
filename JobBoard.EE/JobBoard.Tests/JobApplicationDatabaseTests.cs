using JobBoard.Common.Enums;
using JobBoard.Data;
using JobBoard.Data.Repository;
using JobBoard.Data.UnitOfWork;
using JobBoard.Domain.Entities;
using JobBoard.Dtos;
using JobBoard.Services;
using JobBoard.Tests.Support;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace JobBoard.Tests
{
    [TestClass]
    public class JobApplicationDatabaseTests
    {
        private static TestDatabase _database;

        private AppDbContext _context;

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
            _context.Database.ExecuteSqlCommand("DELETE FROM dbo.JobApplications; DELETE FROM dbo.JobOffers;");
        }

        [TestCleanup]
        public void Cleanup()
        {
            _context?.Dispose();
        }

        [TestMethod]
        public void Apply_StoresOfferNameNormalizedEmailAndUtcDate()
        {
            var offerId = AddOffer("Analista QA", isActive: true);
            var before = DateTime.UtcNow;

            var result = Apply(offerId, "  Ana Pérez  ", "  Ana.Perez@Correo.COM ");

            var after = DateTime.UtcNow;
            Assert.AreEqual(ApplyResult.Saved, result);

            // Otro contexto obliga a leer de la base y no de la memoria de EF.
            using (var context = new AppDbContext(_database.ConnectionString))
            {
                var stored = context.JobApplications.Single();
                Assert.AreEqual(offerId, stored.JobOfferId);
                Assert.AreEqual("Ana Pérez", stored.Name);
                Assert.AreEqual("ana.perez@correo.com", stored.Email);

                // La columna guarda segundos enteros, por eso se admite un segundo de diferencia.
                Assert.IsTrue(stored.AppliedAt >= before.AddSeconds(-1) && stored.AppliedAt <= after.AddSeconds(1),
                    $"Se guardó {stored.AppliedAt:s} y la hora UTC era {before:s}.");
            }
        }

        [TestMethod]
        public void Apply_ToInactiveOffer_IsRejected_AndNothingIsStored()
        {
            var offerId = AddOffer("Inactiva", isActive: false);

            var result = Apply(offerId, "Ana Pérez", "ana@correo.com");

            Assert.AreEqual(ApplyResult.OfferUnavailable, result);
            Assert.AreEqual(0, CountApplications());
        }

        [TestMethod]
        public void Apply_ToMissingOffer_IsRejected_AndNothingIsStored()
        {
            var result = Apply(-1, "Ana Pérez", "ana@correo.com");

            Assert.AreEqual(ApplyResult.OfferUnavailable, result);
            Assert.AreEqual(0, CountApplications());
        }

        [DataTestMethod]
        [DataRow("ana@correo.com")]
        [DataRow("ANA@Correo.com")]
        public void Apply_TwiceWithTheSameEmail_IsAlreadyApplied_AndKeepsOneApplication(string secondEmail)
        {
            var offerId = AddOffer("Analista QA", isActive: true);
            Apply(offerId, "Ana Pérez", "ana@correo.com");

            var result = Apply(offerId, "Ana Pérez", secondEmail);

            Assert.AreEqual(ApplyResult.AlreadyApplied, result);
            Assert.AreEqual(1, CountApplications());
        }

        [TestMethod]
        public void Apply_WithTheSameEmailToAnotherOffer_IsSaved()
        {
            var firstOfferId = AddOffer("Analista QA", isActive: true);
            var secondOfferId = AddOffer("Data Engineer", isActive: true);
            Apply(firstOfferId, "Ana Pérez", "ana@correo.com");

            var result = Apply(secondOfferId, "Ana Pérez", "ana@correo.com");

            Assert.AreEqual(ApplyResult.Saved, result);
            Assert.AreEqual(2, CountApplications());
        }

        [TestMethod]
        public void SaveChanges_OfDuplicateApplication_ThrowsUniqueConstraintException()
        {
            var offerId = AddOffer("Analista QA", isActive: true);
            _context.JobApplications.Add(NewApplication(offerId));
            _context.SaveChanges();

            using (var context = new AppDbContext(_database.ConnectionString))
            {
                new JobApplicationRepository(context).Add(NewApplication(offerId));

                Assert.ThrowsException<UniqueConstraintException>(() => new UnitOfWork(context).SaveChanges());
            }

            Assert.AreEqual(1, CountApplications());
        }

        [TestMethod]
        public void Apply_TwoSimultaneousRequestsWithTheSameEmail_StoreExactlyOneApplication()
        {
            for (var attempt = 1; attempt <= 10; attempt++)
            {
                _context.Database.ExecuteSqlCommand("DELETE FROM dbo.JobApplications");
                var offerId = AddOffer("Oferta " + attempt, isActive: true);

                // La barrera hace que las dos solicitudes arranquen a la vez y compitan por el mismo registro.
                var barrier = new Barrier(2);
                var requests = Enumerable.Range(0, 2)
                    .Select(_ => Task.Run(() =>
                    {
                        barrier.SignalAndWait();
                        return Apply(offerId, "Ana Pérez", "ana@correo.com");
                    }))
                    .ToArray();

                var results = Task.WhenAll(requests).Result;

                CollectionAssert.AreEquivalent(new[] { ApplyResult.Saved, ApplyResult.AlreadyApplied }, results, $"Intento {attempt}.");
                Assert.AreEqual(1, CountApplications(), $"Intento {attempt}.");
            }
        }

        [TestMethod]
        public void RecruiterList_ShowsTheApplicationCountOfEachOffer_IncludingZero()
        {
            var withTwo = AddOffer("Con dos", isActive: true);
            var withOne = AddOffer("Con una", isActive: false);
            AddOffer("Sin postulaciones", isActive: true);
            Apply(withTwo, "Ana Pérez", "ana@correo.com");
            Apply(withTwo, "Luis Gómez", "luis@correo.com");
            _context.JobApplications.Add(NewApplication(withOne));
            _context.SaveChanges();

            var service = new JobOfferService(new JobOfferRepository(_context), new UnitOfWork(_context), AppMapper.Create());
            var counts = service.List(onlyActive: false).ToDictionary(x => x.Title, x => x.ApplicationCount);

            Assert.AreEqual(3, counts.Count);
            Assert.AreEqual(2, counts["Con dos"]);
            Assert.AreEqual(1, counts["Con una"]);
            Assert.AreEqual(0, counts["Sin postulaciones"]);
        }

        [TestMethod]
        public void Delete_OfOfferWithApplications_DeletesNothing_AndKeepsItsApplications()
        {
            var offerId = AddOffer("Con postulaciones", isActive: true);
            Apply(offerId, "Ana Pérez", "ana@correo.com");

            var result = Delete(offerId);

            Assert.AreEqual(DeleteResult.HasApplications, result);
            using (var context = new AppDbContext(_database.ConnectionString))
            {
                Assert.IsTrue(context.JobOffers.Any(x => x.Id == offerId));
                Assert.AreEqual(offerId, context.JobApplications.Single().JobOfferId);
            }
        }

        [TestMethod]
        public void Delete_OfOfferWithoutApplications_RemovesIt_AndKeepsTheOthers()
        {
            var withApplications = AddOffer("Con postulaciones", isActive: true);
            var withoutApplications = AddOffer("Sin postulaciones", isActive: true);
            Apply(withApplications, "Ana Pérez", "ana@correo.com");

            var result = Delete(withoutApplications);

            Assert.AreEqual(DeleteResult.Deleted, result);
            using (var context = new AppDbContext(_database.ConnectionString))
            {
                Assert.AreEqual(withApplications, context.JobOffers.Single().Id);
                Assert.AreEqual(1, context.JobApplications.Count());
            }
        }

        private static DeleteResult Delete(int offerId)
        {
            using (var context = new AppDbContext(_database.ConnectionString))
                return new JobOfferService(new JobOfferRepository(context), new UnitOfWork(context), AppMapper.Create()).Delete(offerId);
        }

        // Cada solicitud usa su propio contexto, como en el sitio, donde hay uno por petición.
        private static ApplyResult Apply(int offerId, string name, string email)
        {
            using (var context = new AppDbContext(_database.ConnectionString))
            {
                var service = new JobApplicationService(
                    new JobOfferRepository(context), new JobApplicationRepository(context), new UnitOfWork(context));

                return service.Apply(new JobApplicationCreateDto { JobOfferId = offerId, Name = name, Email = email });
            }
        }

        private int AddOffer(string title, bool isActive)
        {
            var offer = new JobOffer
            {
                Title = title,
                Description = "Descripción",
                Location = "Bogotá",
                ContractType = ContractType.FullTime,
                PublishedAt = DateTime.UtcNow,
                IsActive = isActive
            };
            _context.JobOffers.Add(offer);
            _context.SaveChanges();
            return offer.Id;
        }

        private static JobApplication NewApplication(int offerId)
        {
            return new JobApplication { JobOfferId = offerId, Name = "Ana Pérez", Email = "ana@correo.com", AppliedAt = DateTime.UtcNow };
        }

        private static int CountApplications()
        {
            using (var context = new AppDbContext(_database.ConnectionString))
                return context.JobApplications.Count();
        }
    }
}
