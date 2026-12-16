using JobBoard.Domain.Entities;

namespace JobBoard.Data.Repository
{
    public interface IJobApplicationRepository
    {
        bool Exists(int jobOfferId, string email);
        void Add(JobApplication application);
    }
}
