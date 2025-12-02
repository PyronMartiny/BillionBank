using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using BillionBankAPI.Models;
using BillionBankWeb.Services;

namespace BillionBankWeb.Pages
{
    public class TransferModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public TransferModel(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        [BindProperty]
        public TransferRequestDto TransferRequest { get; set; } = new TransferRequestDto();

        public List<Account> Accounts { get; set; } = new List<Account>();
        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!SessionService.IsLoggedIn(HttpContext))
            {
                return RedirectToPage("/Index");
            }

            var customerId = SessionService.GetCustomerId(HttpContext);
            if (!customerId.HasValue)
            {
                return RedirectToPage("/Index");
            }

            await LoadAccounts(customerId.Value);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!SessionService.IsLoggedIn(HttpContext))
            {
                return RedirectToPage("/Index");
            }

            var customerId = SessionService.GetCustomerId(HttpContext);
            if (!customerId.HasValue)
            {
                return RedirectToPage("/Index");
            }

            if (!ModelState.IsValid)
            {
                await LoadAccounts(customerId.Value);
                return Page();
            }

            await LoadAccounts(customerId.Value);
            var sourceAccount = Accounts.FirstOrDefault(a => a.AccountID == TransferRequest.SourceAccountID);
            
            if (sourceAccount == null || sourceAccount.CustomerID != customerId.Value)
            {
                ErrorMessage = "Invalid source account selected.";
                return Page();
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/transactions/transfer";

                var transferDto = new
                {
                    SourceAccountID = TransferRequest.SourceAccountID,
                    DestinationAccountID = TransferRequest.DestinationAccountID,
                    Amount = TransferRequest.Amount
                };

                var json = JsonSerializer.Serialize(transferDto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    SuccessMessage = $"Transfer of R{TransferRequest.Amount:F2} completed successfully!";
                    TransferRequest = new TransferRequestDto();
                    await LoadAccounts(customerId.Value);
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    ErrorMessage = errorContent.Contains("Insufficient funds") 
                        ? "Insufficient funds in source account." 
                        : errorContent.Contains("not found") 
                        ? "One or both accounts not found." 
                        : "Transfer failed. Please try again.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"An error occurred: {ex.Message}";
            }

            return Page();
        }

        private async Task LoadAccounts(int customerId)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/accounts/customer/{customerId}";
                
                Accounts = await client.GetFromJsonAsync<List<Account>>(apiUrl) ?? new List<Account>();
            }
            catch
            {
                ErrorMessage = "Unable to load accounts.";
            }
        }
    }

    public class TransferRequestDto
    {
        public int SourceAccountID { get; set; }
        public int DestinationAccountID { get; set; }
        public decimal Amount { get; set; }
    }
}

