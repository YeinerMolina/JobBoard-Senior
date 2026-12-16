using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace JobBoard.Dtos
{
    public class JobOfferListDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public string Location { get; set; }
        public decimal Salary { get; set; }
        public string ContractType { get; set; }
        public DateTime PublishedAt { get; set; }
        public byte[] RowVersion { get; set; }
        public int ApplicationCount { get; set; }
    }


    public class JobOfferCreateDto
    {
        [Required, StringLength(120)]
        public string Title { get; set; }
        [Required, StringLength(4000)]
        public string Description { get; set; }
        [Required, StringLength(120)]
        public string Location { get; set; }
        [Range(0, 100000000)]
        public decimal Salary { get; set; }
        [Required]
        public string ContractType { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class JobOfferUpdateDto : JobOfferCreateDto
    {
        public byte[] RowVersion { get; set; }
    }

    public enum DeleteResult
    {
        Deleted,
        NotFound,
        HasApplications
    }

    public class JobOfferSearchDto
    {
        public string Text { get; set; }
        public string Location { get; set; }
        public string ContractType { get; set; }
        public string Sort { get; set; }
        public int Page { get; set; } = 1;
    }

    public class JobOfferSearchResultDto
    {
        public IEnumerable<JobOfferListDto> Items { get; set; }
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int TotalPages { get; set; }
        public string Sort { get; set; }
        public string ContractType { get; set; }
    }

    public class JobOfferFilterOptionsDto
    {
        public IEnumerable<string> Locations { get; set; }
        public IEnumerable<string> ContractTypes { get; set; }
    }
}
