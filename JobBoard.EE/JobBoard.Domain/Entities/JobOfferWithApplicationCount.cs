namespace JobBoard.Domain.Entities
{
    public class JobOfferWithApplicationCount
    {
        public JobOffer Offer { get; set; }
        public int ApplicationCount { get; set; }
    }
}
