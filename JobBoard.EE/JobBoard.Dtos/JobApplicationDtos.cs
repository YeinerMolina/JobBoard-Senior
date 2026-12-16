namespace JobBoard.Dtos
{
    public class JobApplicationCreateDto
    {
        public int JobOfferId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
    }

    public enum ApplyResult
    {
        Saved,
        AlreadyApplied,
        OfferUnavailable
    }
}
