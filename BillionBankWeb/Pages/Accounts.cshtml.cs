using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Net.Http.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
using BillionBankAPI.Models;
using BillionBankWeb.Services;

namespace BillionBankWeb.Pages
{
    public class AccountsModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public AccountsModel(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public List<Account> Accounts { get; set; } = new List<Account>();
        public string CustomerName { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public string? SuccessMessage { get; set; }

        public async Task<IActionResult> OnGetAsync(string message = null)
        {
            if (!SessionService.IsLoggedIn(HttpContext))
            {
                return RedirectToPage("/Index");
            }

            var customerId = SessionService.GetCustomerId(HttpContext);
            CustomerName = SessionService.GetCustomerName(HttpContext);

            if (!customerId.HasValue)
            {
                return RedirectToPage("/Index");
            }

            if (message == "registered")
            {
                SuccessMessage = "Registration successful! Welcome to Billion Bank. You have received R100 in your first account.";
            }
            else if (message == "loggedin")
            {
                SuccessMessage = "Login successful! Welcome back.";
            }
            else if (message == "accountcreated")
            {
                SuccessMessage = "Account created successfully! Your new account has been added to your account list.";
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/accounts/customer/{customerId.Value}";
                
                Accounts = await client.GetFromJsonAsync<List<Account>>(apiUrl) ?? new List<Account>();
            }
            catch
            {
                ErrorMessage = "Unable to load accounts. Please try again later.";
            }

            return Page();
        }

        public IActionResult OnPostLogout()
        {
            SessionService.ClearSession(HttpContext);
            return RedirectToPage("/Index");
        }
    }
}
