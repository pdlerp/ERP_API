namespace ERP_API.Models
{
    public class BuyerOutstanding
    {
        public int BuyerId { get; set; }
        public string BuyerName { get; set; } = string.Empty;
        public decimal PartyAcceptancePending { get; set; }
        public decimal BankAcceptancePending { get; set; }
        public decimal PaymentPending { get; set; }
        public decimal DocumentsPreparationPending { get; set; }
        public decimal DocumentWaitingforPartySubmission { get; set; }
        public decimal AdvanceDeliveryWithoutLC { get; set; }
        public decimal TotalOutstanding => PartyAcceptancePending + BankAcceptancePending + PaymentPending
            + DocumentsPreparationPending + DocumentWaitingforPartySubmission + AdvanceDeliveryWithoutLC;
        public List<BuyerOutstandingTeam> Teams { get; set; } = new();
    }

    public class BuyerOutstandingTeam
    {
        public string TeamName { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }

    internal class BuyerOutstandingTeamRow : BuyerOutstanding
    {
        public string TeamName { get; set; } = string.Empty;
    }
}
