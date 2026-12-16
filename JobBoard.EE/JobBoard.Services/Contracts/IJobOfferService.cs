using JobBoard.Dtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Services.Contracts
{
    public interface IJobOfferService
    {
        IEnumerable<JobOfferListDto> List(bool onlyActive = true);
        JobOfferSearchResultDto SearchActive(JobOfferSearchDto search);
        JobOfferFilterOptionsDto GetActiveFilterOptions();
        JobOfferListDto Get(int id);
        JobOfferListDto Create(JobOfferCreateDto dto);
        JobOfferUpdateResult Update(int id, JobOfferUpdateDto dto);
        bool? ToggleActive(int id);
        DeleteResult Delete(int id);
    }
}
