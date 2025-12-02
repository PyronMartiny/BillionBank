using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using BillionBankWeb.Services;

namespace BillionBankWeb.Pages
{
    public class EditProfileModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public EditProfileModel(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        [BindProperty]
        public UpdateProfileDto Profile { get; set; } = new UpdateProfileDto();

        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!SessionService.IsLoggedIn(HttpContext))
            {
                return RedirectToPage("/Index");
            }

            var customerId = SessionService.GetCustomerId(HttpContext);
            CustomerName = SessionService.GetCustomerName(HttpContext);
            CustomerEmail = SessionService.GetCustomerEmail(HttpContext);

            if (!customerId.HasValue)
            {
                return RedirectToPage("/Index");
            }

            await LoadCustomerData(customerId.Value);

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
                await LoadCustomerData(customerId.Value);
                return Page();
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/customers/{customerId.Value}";

                var updateDto = new
                {
                    FullName = Profile.FullName,
                    Address = Profile.Address,
                    PhoneNumber = Profile.PhoneNumber
                };

                var json = JsonSerializer.Serialize(updateDto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PutAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                    
                    if (result.TryGetProperty("FullName", out var fullNameElement))
                    {
                        var fullName = fullNameElement.GetString() ?? "";
                        SessionService.SetCustomerSession(HttpContext, customerId.Value, fullName, CustomerEmail);
                        CustomerName = fullName;
                    }

                    SuccessMessage = "Profile updated successfully!";
                    await LoadCustomerData(customerId.Value);
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    ErrorMessage = "Failed to update profile. Please try again.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"An error occurred: {ex.Message}";
            }

            return Page();
        }

        private async Task LoadCustomerData(int customerId)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/customers/{customerId}";
                
                var customer = await client.GetFromJsonAsync<JsonElement>(apiUrl);
                
                if (customer.TryGetProperty("FullName", out var fullName))
                    Profile.FullName = fullName.GetString() ?? CustomerName;
                if (customer.TryGetProperty("Address", out var address))
                    Profile.Address = address.GetString() ?? "";
                if (customer.TryGetProperty("PhoneNumber", out var phone))
                    Profile.PhoneNumber = phone.GetString() ?? "";
            }
            catch
            {
                ErrorMessage = "Unable to load customer data.";
            }
        }
    }

    public class UpdateProfileDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }
}

