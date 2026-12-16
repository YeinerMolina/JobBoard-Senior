using System;

namespace JobBoard.Domain.Entities
{
    public class JobApplication
    {
        public int Id { get; set; }
        public int JobOfferId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public DateTime AppliedAt { get; set; }
    }
}
