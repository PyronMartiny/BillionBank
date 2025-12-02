using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BillionBankAPI.Data;
using BillionBankAPI.Models;
using BillionBankAPI.Utils;

namespace BillionBankAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly BankDbContext _context;

        public CustomersController(BankDbContext context)
        {
            _context = context; // set db
        }

        [HttpPost]
        public IActionResult CreateCustomer([FromBody] CustomerRegistrationDto registrationDto)
        {
            // check null
            if (registrationDto == null)
                return BadRequest("Customer data is required.");

            // check fields
            if (string.IsNullOrWhiteSpace(registrationDto.Email) ||
                string.IsNullOrWhiteSpace(registrationDto.Password) ||
                string.IsNullOrWhiteSpace(registrationDto.FullName))
            {
                return BadRequest("Email, Password, and Full Name are required.");
            }

            if (string.IsNullOrWhiteSpace(registrationDto.SecurityQuestion))
            {
                return BadRequest("Security Question is required.");
            }

            if (string.IsNullOrWhiteSpace(registrationDto.SecurityAnswer))
            {
                return BadRequest("Security Answer is required.");
            }

            // check duplicate
            if (_context.Customers.Any(c => c.Email.ToLower() == registrationDto.Email.ToLower()))
            {
                return BadRequest("An account with this email already exists.");
            }

            // hash password
            var passwordHash = PasswordHasher.HashPassword(registrationDto.Password);
            var securityAnswerHash = PasswordHasher.HashPassword(registrationDto.SecurityAnswer);

            // create customer
            var customer = new Customer
            {
                FullName = registrationDto.FullName,
                Email = registrationDto.Email.ToLower(),
                PasswordHash = passwordHash,
                IDNumber = registrationDto.IDNumber,
                Address = registrationDto.Address,
                PhoneNumber = registrationDto.PhoneNumber,
                SecurityQuestion = registrationDto.SecurityQuestion,
                SecurityAnswerHash = securityAnswerHash
            };

            _context.Customers.Add(customer); // add to db
            _context.SaveChanges(); // save changes

            // create account
            var account = new Account
            {
                CustomerID = customer.CustomerID,
                AccountNumber = "ACC" + customer.CustomerID.ToString("D6"),
                Balance = 100.00m, // starting money
                CreationDate = DateTime.Now
            };
            _context.Accounts.Add(account);
            _context.SaveChanges();

            // return new data
            return Ok(new
            {
                CustomerID = customer.CustomerID,
                FullName = customer.FullName,
                Email = customer.Email,
                FirstAccount = new
                {
                    account.AccountID,
                    account.AccountNumber,
                    account.Balance,
                    account.CreationDate
                }
            });
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginDto loginDto)
        {
            // check input
            if (loginDto == null || string.IsNullOrWhiteSpace(loginDto.Email) || string.IsNullOrWhiteSpace(loginDto.Password))
                return BadRequest("Email and password are required.");

            // find user
            var customer = _context.Customers
                .FirstOrDefault(c => c.Email.ToLower() == loginDto.Email.ToLower());

            if (customer == null)
                return Unauthorized("Invalid email or password.");

            // verify password
            if (!PasswordHasher.VerifyPassword(loginDto.Password, customer.PasswordHash))
                return Unauthorized("Invalid email or password.");

            return Ok(new
            {
                CustomerID = customer.CustomerID,
                FullName = customer.FullName,
                Email = customer.Email,
                Message = "Login successful"
            });
        }

        [HttpGet("security-question/{email}")]
        public IActionResult GetSecurityQuestion(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("Email is required.");

            // find customer
            var customer = _context.Customers
                .FirstOrDefault(c => c.Email.ToLower() == email.ToLower());

            if (customer == null)
                return NotFound("No account found with this email address.");

            // check question
            if (string.IsNullOrWhiteSpace(customer.SecurityQuestion))
                return BadRequest("Security question not found for this account. Please contact support.");

            return Ok(new
            {
                SecurityQuestion = customer.SecurityQuestion,
                Email = customer.Email
            });
        }

        [HttpPost("verify-security-answer")]
        public IActionResult VerifySecurityAnswer([FromBody] VerifySecurityAnswerDto verifyDto)
        {
            // validate input
            if (verifyDto == null || string.IsNullOrWhiteSpace(verifyDto.Email) ||
                string.IsNullOrWhiteSpace(verifyDto.SecurityAnswer))
            {
                return BadRequest("Email and security answer are required.");
            }

            // find customer
            var customer = _context.Customers
                .FirstOrDefault(c => c.Email.ToLower() == verifyDto.Email.ToLower());

            if (customer == null)
                return NotFound("No account found with this email address.");

            // check answer
            if (!PasswordHasher.VerifyPassword(verifyDto.SecurityAnswer, customer.SecurityAnswerHash))
            {
                return Unauthorized("Incorrect security answer.");
            }

            return Ok(new { Message = "Security answer verified successfully." });
        }

        [HttpPost("reset-password")]
        public IActionResult ResetPassword([FromBody] PasswordResetDto resetDto)
        {
            // validate data
            if (resetDto == null || string.IsNullOrWhiteSpace(resetDto.Email) ||
                string.IsNullOrWhiteSpace(resetDto.SecurityAnswer) ||
                string.IsNullOrWhiteSpace(resetDto.NewPassword))
            {
                return BadRequest("Email, security answer, and new password are required.");
            }

            // find customer
            var customer = _context.Customers
                .FirstOrDefault(c => c.Email.ToLower() == resetDto.Email.ToLower());

            if (customer == null)
                return NotFound("No account found with this email address.");

            // verify answer
            if (!PasswordHasher.VerifyPassword(resetDto.SecurityAnswer, customer.SecurityAnswerHash))
                return Unauthorized("Incorrect security answer.");

            // update password
            customer.PasswordHash = PasswordHasher.HashPassword(resetDto.NewPassword);
            _context.SaveChanges(); // save update

            return Ok(new { Message = "Password reset successful." });
        }

        [HttpPut("{id}")]
        public IActionResult UpdateCustomer(int id, [FromBody] UpdateCustomerDto updateDto)
        {
            if (updateDto == null)
                return BadRequest("Update data is required.");

            // find customer
            var customer = _context.Customers.Find(id);
            if (customer == null)
                return NotFound($"Customer with ID {id} not found.");

            // update fields
            if (!string.IsNullOrWhiteSpace(updateDto.FullName))
                customer.FullName = updateDto.FullName;

            if (!string.IsNullOrWhiteSpace(updateDto.Address))
                customer.Address = updateDto.Address;

            if (!string.IsNullOrWhiteSpace(updateDto.PhoneNumber))
                customer.PhoneNumber = updateDto.PhoneNumber;

            _context.SaveChanges(); // commit changes

            return Ok(new
            {
                CustomerID = customer.CustomerID,
                FullName = customer.FullName,
                Email = customer.Email,
                Address = customer.Address,
                PhoneNumber = customer.PhoneNumber,
                Message = "Customer information updated successfully."
            });
        }

        [HttpGet("{id}")]
        public IActionResult GetCustomer(int id)
        {
            // get by id
            var customer = _context.Customers.Find(id);
            if (customer == null)
                return NotFound($"Customer with ID {id} not found.");

            // return customer info
            return Ok(new
            {
                CustomerID = customer.CustomerID,
                FullName = customer.FullName,
                Email = customer.Email,
                IDNumber = customer.IDNumber,
                Address = customer.Address,
                PhoneNumber = customer.PhoneNumber
            });
        }
    }
}
