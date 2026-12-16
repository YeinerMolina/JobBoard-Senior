using JobBoard.Tests.Support;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace JobBoard.Tests
{
    [TestClass]
    public class ConfigurationTests
    {
        [TestMethod]
        public void AutoMapper_WithAllTheApplicationProfiles_IsValid()
        {
            AppMapper.Configuration.AssertConfigurationIsValid();
        }

        [DataTestMethod]
        [DataRow("en-US")]
        [DataRow("de-DE")]
        public void Salary_IsFormattedInColombianPesos_WhateverTheMachineCulture(string machineCulture)
        {
            var webConfig = XDocument.Load(RepositoryFiles.GetPath("JobBoard.EE/JobBoard.Web/Web.config"));
            var declaredCulture = (string)webConfig.Descendants("globalization").SingleOrDefault()?.Attribute("culture");

            // Igual que ASP.NET: si Web.config no declara una cultura, se usa la de la máquina.
            var culture = CultureInfo.GetCultureInfo(declaredCulture ?? machineCulture);
            var salary = 12000000m.ToString("C0", culture);

            // Según la versión de Windows, el espacio después del símbolo puede ser normal o de no separación.
            Assert.AreEqual("$ 12.000.000", Regex.Replace(salary, @"\s", " "));
        }
    }
}
