using System;
using System.Collections.Generic;

namespace BillionBankAPI.Models
{
    public class Account
    {
        public int AccountID { get; set; }
        public int CustomerID { get; set; }
        public string AccountNumber { get; set; }
        public decimal Balance { get; set; }
        public DateTime CreationDate { get; set; }
        public List<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}

