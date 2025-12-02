using System;
using System.Collections.Generic;
using System.Globalization;

namespace BillionBankAPI.Models
{
    public class Transaction
    {
        public int TransactionID { get; set; }
        public int SourceAccountID { get; set; }
        public int DestinationAccountID { get; set; }
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; }

        public string GetFormattedTransactionDate()
        {
            return TransactionDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        public string GetFormattedAmount()
        {
            return Amount.ToString("C", CultureInfo.GetCultureInfo("en-US"));
        }
    }
}
