using JobBoard.Domain.Entities;
using System.Linq;

namespace JobBoard.Data.Repository
{
    public class JobApplicationRepository : IJobApplicationRepository
    {
        private readonly AppDbContext _ctx;

        public JobApplicationRepository(AppDbContext ctx)
        {
            _ctx = ctx;
        }

        public bool Exists(int jobOfferId, string email)
            => _ctx.JobApplications.Any(x => x.JobOfferId == jobOfferId && x.Email == email);

        public void Add(JobApplication application) => _ctx.JobApplications.Add(application);
    }
}
