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

namespace JobBoard.Tests
{
    [TestClass]
    public class CandidateSearchDatabaseTests
    {
        private static readonly DateTime BaseDate = new DateTime(2025, 1, 1);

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
        public void Search_FindsAWordThatIsOnlyInTheDescription_IgnoringCase()
        {
            AddOffer("Desarrollador Frontend", description: "Experiencia con Angular y TypeScript");
            AddOffer("Desarrollador Backend", description: "APIs con ASP.NET");

            var result = Search(text: "ANGULAR");

            CollectionAssert.AreEqual(new[] { "Desarrollador Frontend" }, Titles(result));
            Assert.AreEqual(1, result.TotalCount);
        }

        [TestMethod]
        public void Search_ByText_FindsItInTheTitle()
        {
            AddOffer("Analista QA", description: "Pruebas manuales");
            AddOffer("Diseñador UX", description: "Prototipos");

            var result = Search(text: "  analista ");

            CollectionAssert.AreEqual(new[] { "Analista QA" }, Titles(result));
        }

        [TestMethod]
        public void Search_ByText_TreatsLikeWildcardsAsPlainText()
        {
            AddOffer("Comisión del 50% sobre ventas");
            AddOffer("Asesor comercial");

            var result = Search(text: "%");

            CollectionAssert.AreEqual(new[] { "Comisión del 50% sobre ventas" }, Titles(result));
        }

        [TestMethod]
        public void Search_ByLocation_MatchesTheWholeCity()
        {
            AddOffer("En Cali", location: "Cali");
            AddOffer("En Cali Norte", location: "Cali Norte");
            AddOffer("En Bogotá", location: "Bogotá");

            var result = Search(location: "Cali");

            CollectionAssert.AreEqual(new[] { "En Cali" }, Titles(result));
        }

        [TestMethod]
        public void Search_ByContract_ReturnsOnlyThatContract()
        {
            AddOffer("Completo", contractType: ContractType.FullTime);
            AddOffer("Pasantía", contractType: ContractType.Internship);

            var result = Search(contractType: "Internship");

            CollectionAssert.AreEqual(new[] { "Pasantía" }, Titles(result));
            Assert.AreEqual("Internship", result.ContractType);
        }

        [TestMethod]
        public void Search_WithTextCityAndContract_ReturnsOnlyOffersThatMatchAllOfThem()
        {
            AddOffer("Angular en Bogotá completo", location: "Bogotá", contractType: ContractType.FullTime);
            AddOffer("Angular en Bogotá pasantía", location: "Bogotá", contractType: ContractType.Internship);
            AddOffer("Angular en Cali completo", location: "Cali", contractType: ContractType.FullTime);
            AddOffer("React en Bogotá completo", location: "Bogotá", contractType: ContractType.FullTime);

            var result = Search(text: "angular", location: "Bogotá", contractType: "FullTime");

            CollectionAssert.AreEqual(new[] { "Angular en Bogotá completo" }, Titles(result));
            Assert.AreEqual(1, result.TotalCount);
        }

        [DataTestMethod]
        [DataRow("date_desc", "Nueva,Empate B,Empate A,Antigua")]
        [DataRow("date_asc", "Antigua,Empate A,Empate B,Nueva")]
        [DataRow("salary_desc", "Antigua,Empate B,Empate A,Nueva")]
        [DataRow("salary_asc", "Nueva,Empate A,Empate B,Antigua")]
        public void Search_SortsByTheChosenOrder_AndBreaksTiesById(string sort, string expectedTitles)
        {
            AddOffer("Antigua", publishedAt: BaseDate, salary: 9000000m);
            AddOffer("Empate A", publishedAt: BaseDate.AddDays(1), salary: 5000000m);
            AddOffer("Empate B", publishedAt: BaseDate.AddDays(1), salary: 5000000m);
            AddOffer("Nueva", publishedAt: BaseDate.AddDays(2), salary: 1000000m);

            var result = Search(sort: sort);

            CollectionAssert.AreEqual(expectedTitles.Split(','), Titles(result));
            Assert.AreEqual(sort, result.Sort);
        }

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("salary")]
        [DataRow("DATE_ASC")]
        public void Search_WithUnknownSort_UsesNewestFirst(string sort)
        {
            AddOffer("Antigua", publishedAt: BaseDate);
            AddOffer("Nueva", publishedAt: BaseDate.AddDays(1));

            var result = Search(sort: sort);

            CollectionAssert.AreEqual(new[] { "Nueva", "Antigua" }, Titles(result));
            Assert.AreEqual("date_desc", result.Sort);
        }

        [DataTestMethod]
        [DataRow("Freelance")]
        [DataRow("99")]
        [DataRow("FullTime,Internship")]
        public void Search_WithUnknownContract_DoesNotFilterByContract(string contractType)
        {
            AddOffer("Completo", contractType: ContractType.FullTime);
            AddOffer("Pasantía", contractType: ContractType.Internship);

            var result = Search(contractType: contractType);

            Assert.AreEqual(2, result.TotalCount);
            Assert.IsNull(result.ContractType);
        }

        [TestMethod]
        public void Search_ReturnsTwelveOffersPerPage_WithTheTotalOfResults()
        {
            AddNumberedOffers(30);

            var result = Search(page: 2);

            Assert.AreEqual(30, result.TotalCount);
            Assert.AreEqual(3, result.TotalPages);
            Assert.AreEqual(2, result.Page);
            CollectionAssert.AreEqual(Enumerable.Range(13, 12).Select(NumberedTitle).ToArray(), Titles(result));
        }

        [DataTestMethod]
        [DataRow(4, 3)]
        [DataRow(999999, 3)]
        [DataRow(0, 1)]
        [DataRow(-5, 1)]
        public void Search_WithPageOutOfRange_ReturnsTheNearestPage(int requestedPage, int expectedPage)
        {
            AddNumberedOffers(30);

            var result = Search(page: requestedPage);

            Assert.AreEqual(expectedPage, result.Page);
            var firstNumber = (expectedPage - 1) * 12 + 1;
            var expected = Enumerable.Range(firstNumber, Math.Min(12, 30 - firstNumber + 1)).Select(NumberedTitle).ToArray();
            CollectionAssert.AreEqual(expected, Titles(result));
        }

        [TestMethod]
        public void Search_WithoutResults_ReturnsAnEmptyFirstPage()
        {
            AddOffer("Analista QA");

            var result = Search(text: "inexistente", page: 3);

            Assert.AreEqual(0, result.TotalCount);
            Assert.AreEqual(1, result.Page);
            Assert.AreEqual(1, result.TotalPages);
            Assert.AreEqual(0, result.Items.Count());
        }

        [TestMethod]
        public void Search_ReturnsOnlyActiveOffers()
        {
            AddOffer("Activa Angular");
            AddOffer("Inactiva Angular", isActive: false);

            var result = Search(text: "angular");

            CollectionAssert.AreEqual(new[] { "Activa Angular" }, Titles(result));
            Assert.AreEqual(1, result.TotalCount);
        }

        [TestMethod]
        public void FilterOptions_ComeOnlyFromActiveOffers_WithoutRepeats()
        {
            AddOffer("Uno", location: "Medellín", contractType: ContractType.FullTime);
            AddOffer("Dos", location: "Bogotá", contractType: ContractType.FullTime);
            AddOffer("Tres", location: "Bogotá", contractType: ContractType.Internship);
            AddOffer("Inactiva", location: "Cali", contractType: ContractType.Contractor, isActive: false);

            var options = _service.GetActiveFilterOptions();

            CollectionAssert.AreEqual(new[] { "Bogotá", "Medellín" }, options.Locations.ToArray());
            CollectionAssert.AreEquivalent(new[] { "FullTime", "Internship" }, options.ContractTypes.ToArray());
        }

        private JobOfferSearchResultDto Search(string text = null, string location = null, string contractType = null, string sort = null, int page = 1)
        {
            return _service.SearchActive(new JobOfferSearchDto
            {
                Text = text,
                Location = location,
                ContractType = contractType,
                Sort = sort,
                Page = page
            });
        }

        private static string[] Titles(JobOfferSearchResultDto result) => result.Items.Select(x => x.Title).ToArray();

        private static string NumberedTitle(int number) => $"Oferta {number:00}";

        // La oferta 01 es la más reciente para que el orden por defecto coincida con la numeración.
        private void AddNumberedOffers(int count)
        {
            for (var number = 1; number <= count; number++)
                AddOffer(NumberedTitle(number), publishedAt: BaseDate.AddDays(count - number));
        }

        private void AddOffer(string title, string description = "Descripción", string location = "Bogotá",
            ContractType contractType = ContractType.FullTime, DateTime? publishedAt = null, decimal salary = 0, bool isActive = true)
        {
            _context.JobOffers.Add(new JobOffer
            {
                Title = title,
                Description = description,
                Location = location,
                ContractType = contractType,
                Salary = salary,
                PublishedAt = publishedAt ?? BaseDate,
                IsActive = isActive
            });
            _context.SaveChanges();
        }
    }
}
