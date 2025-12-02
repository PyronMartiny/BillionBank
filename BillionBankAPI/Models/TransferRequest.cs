namespace BillionBankAPI.Models
{
    public class TransferRequest
    {
        public int SourceAccountID { get; set; }          // The account money comes from
        public int DestinationAccountID { get; set; }     // The account money goes to
        public decimal Amount { get; set; }               // How much money to transfer
    }
}