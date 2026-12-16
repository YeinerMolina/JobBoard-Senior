using JobBoard.Dtos;

namespace JobBoard.Services.Contracts
{
    public interface IJobApplicationService
    {
        ApplyResult Apply(JobApplicationCreateDto dto);
    }
}
