using JobBoard.Domain.Entities;
using System.Data.Entity.ModelConfiguration;

namespace JobBoard.Data.Configurations
{
    public class JobApplicationMap : EntityTypeConfiguration<JobApplication>
    {
        public JobApplicationMap()
        {
            ToTable("JobApplications");
            HasKey(x => x.Id);

            Property(x => x.Name).IsRequired().HasMaxLength(120);
            Property(x => x.Email).IsRequired().HasMaxLength(254);
            Property(x => x.AppliedAt).IsRequired().HasColumnType("datetime2");
        }
    }
}
