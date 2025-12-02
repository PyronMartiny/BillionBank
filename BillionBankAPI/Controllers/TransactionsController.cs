using Microsoft.AspNetCore.Mvc;
using BillionBankAPI.Data;
using BillionBankAPI.Models;
using System;
using System.IO;
using System.Linq;
using System.Text;

namespace BillionBankAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TransactionsController : ControllerBase
    {
        private readonly BankDbContext _context;
        private readonly string logFilePath;
        private static readonly object _lockObject = new object();

        public TransactionsController(BankDbContext context)
        {
            _context = context; // set db context

            // create logs folder
            var logsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
            if (!Directory.Exists(logsDirectory))
            {
                Directory.CreateDirectory(logsDirectory);
            }

            // set log path
            logFilePath = Path.Combine(logsDirectory, "TransactionsLog.txt");
        }

        [HttpGet("account/{accountId}")]
        public IActionResult GetTransactionsByAccount(int accountId)
        {
            // find transactions
            var transactions = _context.Transactions
                .Where(t => t.SourceAccountID == accountId || t.DestinationAccountID == accountId)
                .ToList();

            if (!transactions.Any())
                return NotFound("No transactions found for this account.");

            return Ok(transactions);
        }

        // POST: api/transactions/transfer
        [HttpPost("transfer")]
        public IActionResult Transfer([FromBody] TransferRequest transferRequest)
        {
            // check request
            if (transferRequest == null)
                return BadRequest("Transfer request is required.");

            // check amount
            if (transferRequest.Amount <= 0)
                return BadRequest("Transfer amount must be greater than zero.");

            // same account check
            if (transferRequest.SourceAccountID == transferRequest.DestinationAccountID)
                return BadRequest("Source and destination accounts cannot be the same.");

            // find both accounts
            var source = _context.Accounts.FirstOrDefault(a => a.AccountID == transferRequest.SourceAccountID);
            var destination = _context.Accounts.FirstOrDefault(a => a.AccountID == transferRequest.DestinationAccountID);

            if (source == null || destination == null)
                return NotFound("One or both accounts not found.");

            // check balance
            if (source.Balance < transferRequest.Amount)
                return BadRequest("Insufficient funds in source account.");

            // make transaction
            var transaction = new Transaction
            {
                SourceAccountID = transferRequest.SourceAccountID,
                DestinationAccountID = transferRequest.DestinationAccountID,
                Amount = transferRequest.Amount,
                TransactionDate = DateTime.Now
            };

            // save old balances
            decimal sourceBalanceBefore = source.Balance;
            decimal destinationBalanceBefore = destination.Balance;

            // update balances
            source.Balance -= transferRequest.Amount;
            destination.Balance += transferRequest.Amount;

            _context.Transactions.Add(transaction);
            _context.Accounts.Update(source);
            _context.Accounts.Update(destination);
            _context.SaveChanges(); // save to db

            // get customers
            var sourceCustomer = _context.Customers.FirstOrDefault(c => c.CustomerID == source.CustomerID);
            var destinationCustomer = _context.Customers.FirstOrDefault(c => c.CustomerID == destination.CustomerID);

            // write to log file
            WriteToLogFile(transaction, source, destination, sourceBalanceBefore, destinationBalanceBefore,
                         sourceCustomer, destinationCustomer);

            // return success
            return Ok(new
            {
                TransactionID = transaction.TransactionID,
                SourceAccountNumber = source.AccountNumber,
                DestinationAccountNumber = destination.AccountNumber,
                Amount = transferRequest.Amount,
                TransactionDate = transaction.TransactionDate,
                SourceAccountNewBalance = source.Balance,
                DestinationAccountNewBalance = destination.Balance,
                Message = "Transfer completed successfully."
            });
        }

        [HttpPost]
        public IActionResult CreateTransaction([FromBody] Transaction transaction)
        {
            // find accounts
            var source = _context.Accounts.Find(transaction.SourceAccountID);
            var destination = _context.Accounts.Find(transaction.DestinationAccountID);

            if (source == null || destination == null)
                return NotFound("One or both accounts not found.");

            // check funds
            if (source.Balance < transaction.Amount)
                return BadRequest("Insufficient funds in source account.");

            decimal sourceBalanceBefore = source.Balance;
            decimal destinationBalanceBefore = destination.Balance;

            // adjust balances
            source.Balance -= transaction.Amount;
            destination.Balance += transaction.Amount;

            transaction.TransactionDate = DateTime.Now;

            _context.Transactions.Add(transaction);
            _context.SaveChanges(); // save transaction

            // get customer info
            var sourceCustomer = _context.Customers.FirstOrDefault(c => c.CustomerID == source.CustomerID);
            var destinationCustomer = _context.Customers.FirstOrDefault(c => c.CustomerID == destination.CustomerID);

            // log transaction
            WriteToLogFile(transaction, source, destination, sourceBalanceBefore, destinationBalanceBefore,
                         sourceCustomer, destinationCustomer);

            return Ok(transaction);
        }

        private void WriteToLogFile(Transaction transaction, Account sourceAccount, Account destinationAccount,
                                   decimal sourceBalanceBefore, decimal destinationBalanceBefore,
                                   Customer? sourceCustomer, Customer? destinationCustomer)
        {
            try
            {
                lock (_lockObject) // thread safety
                {
                    var logEntry = new StringBuilder();
                    logEntry.AppendLine("=".PadRight(80, '='));
                    logEntry.AppendLine($"TRANSACTION LOG - {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    logEntry.AppendLine("=".PadRight(80, '='));
                    logEntry.AppendLine($"Transaction ID: {transaction.TransactionID}");
                    logEntry.AppendLine($"Transaction Date: {transaction.TransactionDate:yyyy-MM-dd HH:mm:ss}");
                    logEntry.AppendLine($"Amount: R{transaction.Amount:F2}");
                    logEntry.AppendLine();

                    // source info
                    logEntry.AppendLine("SOURCE ACCOUNT:");
                    logEntry.AppendLine($"  Account ID: {sourceAccount.AccountID}");
                    logEntry.AppendLine($"  Account Number: {sourceAccount.AccountNumber}");
                    logEntry.AppendLine($"  Customer ID: {sourceAccount.CustomerID}");
                    if (sourceCustomer != null)
                    {
                        logEntry.AppendLine($"  Customer Name: {sourceCustomer.FullName}");
                        logEntry.AppendLine($"  Customer Email: {sourceCustomer.Email}");
                    }
                    logEntry.AppendLine($"  Balance Before: R{sourceBalanceBefore:F2}");
                    logEntry.AppendLine($"  Balance After: R{sourceAccount.Balance:F2}");
                    logEntry.AppendLine();

                    // destination info
                    logEntry.AppendLine("DESTINATION ACCOUNT:");
                    logEntry.AppendLine($"  Account ID: {destinationAccount.AccountID}");
                    logEntry.AppendLine($"  Account Number: {destinationAccount.AccountNumber}");
                    logEntry.AppendLine($"  Customer ID: {destinationAccount.CustomerID}");
                    if (destinationCustomer != null)
                    {
                        logEntry.AppendLine($"  Customer Name: {destinationCustomer.FullName}");
                        logEntry.AppendLine($"  Customer Email: {destinationCustomer.Email}");
                    }
                    logEntry.AppendLine($"  Balance Before: R{destinationBalanceBefore:F2}");
                    logEntry.AppendLine($"  Balance After: R{destinationAccount.Balance:F2}");
                    logEntry.AppendLine();

                    logEntry.AppendLine("=".PadRight(80, '='));
                    logEntry.AppendLine();

                    // append log
                    System.IO.File.AppendAllText(logFilePath, logEntry.ToString(), Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                // log error
                System.Diagnostics.Debug.WriteLine($"Error writing to transaction log: {ex.Message}");
            }
        }
    }
}
