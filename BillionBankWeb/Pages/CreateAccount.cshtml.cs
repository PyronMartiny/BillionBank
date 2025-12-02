using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BillionBankAPI.Models;
using BillionBankWeb.Services;

namespace BillionBankWeb.Pages
{
    public class CreateAccountModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public CreateAccountModel(IHttpClientFactory httpClientFactory, IConfiguration configuration) // setup http client
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public Account? NewAccount { get; set; }
        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public int ExistingAccountCount { get; set; } = 0;

        public async Task<IActionResult> OnGetAsync() // load page
        {
            if (!SessionService.IsLoggedIn(HttpContext)) // check login
            {
                return RedirectToPage("/Index");
            }

            var customerId = SessionService.GetCustomerId(HttpContext); // get customer id
            CustomerName = SessionService.GetCustomerName(HttpContext); // get name

            if (!customerId.HasValue) // validate id
            {
                return RedirectToPage("/Index");
            }

            await LoadAccountCount(customerId.Value); // load account info

            return Page(); // show page
        }

        public async Task<IActionResult> OnPostAsync() // on submit
        {
            if (!SessionService.IsLoggedIn(HttpContext)) // must be logged in
            {
                return RedirectToPage("/Index");
            }

            var customerId = SessionService.GetCustomerId(HttpContext); // get id
            CustomerName = SessionService.GetCustomerName(HttpContext); // get name

            if (!customerId.HasValue) // check again
            {
                return RedirectToPage("/Index");
            }

            try
            {
                var client = _httpClientFactory.CreateClient(); // make client
                var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/accounts/customer/{customerId.Value}"; // api url

                var response = await client.PostAsync(apiUrl, null); // send post

                if (response.IsSuccessStatusCode) // check success
                {
                    var accountJson = await response.Content.ReadAsStringAsync(); // read json
                    NewAccount = JsonSerializer.Deserialize<Account>(accountJson, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    SuccessMessage = "Account created successfully!"; // success msg
                    return RedirectToPage("/Accounts", new { message = "accountcreated" }); // redirect
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync(); // read error
                    ErrorMessage = "Failed to create account. Please try again."; // show error
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"An error occurred: {ex.Message}"; // exception msg
            }

            await LoadAccountCount(customerId.Value); // reload data
            return Page(); // stay on page
        }

        private async Task LoadAccountCount(int customerId) // count accounts
        {
            try
            {
                var client = _httpClientFactory.CreateClient(); // create client
                var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/accounts/customer/{customerId}"; // endpoint

                var accounts = await client.GetFromJsonAsync<List<Account>>(apiUrl) ?? new List<Account>(); // fetch list
                ExistingAccountCount = accounts.Count; // count accounts
            }
            catch
            {
                // ignore api errors
            }
        }
    }
}
