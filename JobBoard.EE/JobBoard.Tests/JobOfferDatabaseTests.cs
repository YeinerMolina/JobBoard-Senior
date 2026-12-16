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
using System.Data.SqlClient;
using System.Linq;

namespace JobBoard.Tests
{
    [TestClass]
    public class JobOfferDatabaseTests
    {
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
        public void Create_StoresTheOffer_WithItsContractAndUtcPublicationDate()
        {
            var before = DateTime.UtcNow;

            _service.Create(new JobOfferCreateDto
            {
                Title = "Diseñador UX/UI",
                Description = "Wireframes y prototipos",
                Location = "Bogotá",
                Salary = 7500000.50m,
                ContractType = "Contractor",
                IsActive = false
            });

            var after = DateTime.UtcNow;

            // Otro contexto obliga a leer de la base y no de la memoria de EF.
            using (var context = new AppDbContext(_database.ConnectionString))
            {
                var stored = context.JobOffers.Single();
                Assert.AreEqual("Diseñador UX/UI", stored.Title);
                Assert.AreEqual("Wireframes y prototipos", stored.Description);
                Assert.AreEqual("Bogotá", stored.Location);
                Assert.AreEqual(7500000.50m, stored.Salary);
                Assert.AreEqual(ContractType.Contractor, stored.ContractType);
                Assert.IsFalse(stored.IsActive);

                // La columna guarda segundos enteros, por eso se admite un segundo de diferencia.
                Assert.IsTrue(stored.PublishedAt >= before.AddSeconds(-1) && stored.PublishedAt <= after.AddSeconds(1),
                    $"Se guardó {stored.PublishedAt:s} y la hora UTC era {before:s}.");
            }
        }

        [TestMethod]
        public void CandidateList_ReturnsOnlyActiveOffers_NewestFirst()
        {
            AddOffersInMixedOrder();

            var titles = _service.List().Select(x => x.Title).ToArray();

            CollectionAssert.AreEqual(new[] { "Nueva", "Antigua" }, titles);
        }

        [TestMethod]
        public void RecruiterList_ReturnsAllOffers_NewestFirst()
        {
            AddOffersInMixedOrder();

            var titles = _service.List(onlyActive: false).Select(x => x.Title).ToArray();

            CollectionAssert.AreEqual(new[] { "Nueva", "Inactiva", "Antigua" }, titles);
        }

        [TestMethod]
        public void Delete_RemovesOnlyThatOffer()
        {
            AddOffersInMixedOrder();
            var id = _context.JobOffers.Single(x => x.Title == "Nueva").Id;

            Assert.AreEqual(DeleteResult.Deleted, _service.Delete(id));
            CollectionAssert.AreEquivalent(new[] { "Inactiva", "Antigua" }, _context.JobOffers.Select(x => x.Title).ToArray());
        }

        [TestMethod]
        public void Delete_OfMissingOffer_DoesNotFail_AndKeepsTheOthers()
        {
            AddOffersInMixedOrder();

            Assert.AreEqual(DeleteResult.NotFound, _service.Delete(-1));
            Assert.AreEqual(3, _context.JobOffers.Count());
        }

        [DataTestMethod]
        [DataRow(-1)]
        [DataRow(6)]
        [DataRow(99)]
        public void Database_RejectsContractOutOfRange(int contractType)
        {
            var exception = Assert.ThrowsException<SqlException>(() => InsertWithContract(contractType));

            StringAssert.Contains(exception.Message, "CK_JobOffers_ContractType");
            Assert.AreEqual(0, _context.JobOffers.Count());
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(5)]
        public void Database_AcceptsContractAtTheLimits(int contractType)
        {
            InsertWithContract(contractType);

            Assert.AreEqual(contractType, (int)_context.JobOffers.Single().ContractType);
        }

        private void AddOffersInMixedOrder()
        {
            AddOffer("Antigua", new DateTime(2025, 1, 1), isActive: true);
            AddOffer("Nueva", new DateTime(2025, 3, 1), isActive: true);
            AddOffer("Inactiva", new DateTime(2025, 2, 1), isActive: false);
        }

        private void AddOffer(string title, DateTime publishedAt, bool isActive)
        {
            _context.JobOffers.Add(new JobOffer
            {
                Title = title,
                Description = "Descripción",
                Location = "Bogotá",
                ContractType = ContractType.FullTime,
                PublishedAt = publishedAt,
                IsActive = isActive
            });
            _context.SaveChanges();
        }

        private void InsertWithContract(int contractType)
        {
            _context.Database.ExecuteSqlCommand(
                "INSERT INTO dbo.JobOffers (Title, [Description], [Location], ContractType) VALUES (N'Oferta', N'Texto', N'Cali', @p0)",
                contractType);
        }
    }
}
