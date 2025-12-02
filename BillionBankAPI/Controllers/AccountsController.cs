using Microsoft.AspNetCore.Mvc;
using BillionBankAPI.Data;
using BillionBankAPI.Models;
using System.Linq;

namespace BillionBankAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountsController : ControllerBase
    {
        private readonly BankDbContext _context;

        public AccountsController(BankDbContext context)
        {
            _context = context; // set db
        }

        [HttpGet("customer/{customerId}")]
        public IActionResult GetAccountsByCustomer(int customerId)
        {
            // get all accounts
            var accounts = _context.Accounts
                .Where(a => a.CustomerID == customerId)
                .ToList();

            if (!accounts.Any())
                return Ok(new List<Account>()); // empty list

            return Ok(accounts); // return data
        }

        [HttpGet("details/{accountId}")]
        public IActionResult GetAccountDetails(int accountId)
        {
            // find account
            var account = _context.Accounts
                .Where(a => a.AccountID == accountId)
                .Select(a => new
                {
                    a.AccountID,
                    a.CustomerID,
                    a.AccountNumber,
                    a.Balance,
                    a.CreationDate,
                    // get all transactions
                    Transactions = _context.Transactions
                        .Where(t => t.SourceAccountID == accountId || t.DestinationAccountID == accountId)
                        .Select(t => new
                        {
                            t.TransactionID,
                            t.SourceAccountID,
                            t.DestinationAccountID,
                            t.Amount,
                            t.TransactionDate
                        }).ToList()
                })
                .FirstOrDefault();

            if (account == null)
                return NotFound("Account not found."); // no match

            return Ok(account); // return result
        }

        [HttpPost("customer/{customerId}")]
        public IActionResult CreateAccount(int customerId)
        {
            // check customer
            var customer = _context.Customers.Find(customerId);
            if (customer == null)
                return NotFound("Customer not found."); // invalid id

            // first account check
            bool isFirstAccount = !_context.Accounts.Any(a => a.CustomerID == customerId);

            // make account
            var newAccount = new Account
            {
                CustomerID = customerId,
                AccountNumber = "ACC" + (_context.Accounts.Count() + 1).ToString("D6"),
                Balance = isFirstAccount ? 100.00m : 0.00m, // bonus if first
                CreationDate = DateTime.Now // set time
            };

            _context.Accounts.Add(newAccount); // add to db
            _context.SaveChanges(); // save now

            return Ok(newAccount); // send back
        }
    }
}
