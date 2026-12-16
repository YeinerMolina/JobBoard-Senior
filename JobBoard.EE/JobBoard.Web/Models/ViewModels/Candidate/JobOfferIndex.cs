using System;
using System.Collections.Generic;

namespace JobBoard.Web.Models.ViewModels.Candidate
{
    public class JobOfferIndex
    {
        public string Text { get; set; }
        public string Location { get; set; }
        public string Contract { get; set; }
        public string Sort { get; set; }
        public int Page { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }

        public IEnumerable<JobOfferListItem> Items { get; set; }
        public IEnumerable<string> Locations { get; set; }
        public IEnumerable<ContractTypeOption> ContractTypes { get; set; }
    }

    public class JobOfferListItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Location { get; set; }
        public decimal Salary { get; set; }
        public string ContractType { get; set; }
        public string ContractTypeName { get; set; }
        public DateTime PublishedAt { get; set; }
    }

    public class ContractTypeOption
    {
        public string Value { get; set; }
        public string Name { get; set; }
    }
}
