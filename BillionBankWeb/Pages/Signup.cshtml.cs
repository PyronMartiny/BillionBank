using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using BillionBankWeb.Services;

namespace BillionBankWeb.Pages
{
    public class SignupModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;

        public SignupModel(IHttpClientFactory httpClientFactory, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
        }

        [BindProperty]
        public CustomerRegistrationDto Customer { get; set; } = new CustomerRegistrationDto();

        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        public IActionResult OnGet()
        {
            if (SessionService.IsLoggedIn(HttpContext))
            {
                return RedirectToPage("/Accounts");
            }
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var client = _httpClientFactory.CreateClient();
            var apiUrl = $"{_config["ApiSettings:BaseUrl"]}/customers";

            var registrationDto = new
            {
                FullName = Customer.FullName,
                Email = Customer.Email,
                Password = Customer.Password,
                IDNumber = Customer.IdNumber,
                Address = Customer.Address,
                PhoneNumber = Customer.PhoneNumber,
                SecurityQuestion = Customer.SecurityQuestion,
                SecurityAnswer = Customer.SecurityAnswer
            };

            var json = JsonSerializer.Serialize(registrationDto);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    
                    int customerId = 0;
                    string fullName = "";
                    string email = "";

                    if (result.TryGetProperty("Customer", out var customerElement))
                    {
                        if (customerElement.TryGetProperty("CustomerID", out var nestedCustomerId))
                            customerId = nestedCustomerId.GetInt32();
                        if (customerElement.TryGetProperty("FullName", out var nestedFullName))
                            fullName = nestedFullName.GetString() ?? "";
                        if (customerElement.TryGetProperty("Email", out var nestedEmail))
                            email = nestedEmail.GetString() ?? "";
                    }
                    else
                    {
                        if (result.TryGetProperty("CustomerID", out var customerIdElement))
                            customerId = customerIdElement.GetInt32();
                        if (result.TryGetProperty("FullName", out var fullNameElement))
                            fullName = fullNameElement.GetString() ?? "";
                        if (result.TryGetProperty("Email", out var emailElement))
                            email = emailElement.GetString() ?? "";
                    }

                    if (customerId > 0 && !string.IsNullOrEmpty(email))
                    {
                        SessionService.SetCustomerSession(HttpContext, customerId, fullName, email);

                        return RedirectToPage("/Accounts", new { message = "registered" });
                    }
                    else
                    {
                        ErrorMessage = "Registration successful, but unable to retrieve customer information. Please try logging in.";
                    }
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    ErrorMessage = "Registration failed. " + (errorContent.Contains("already exists") ? "An account with this email already exists." : "Please check your information and try again.");
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"An error occurred during registration: {ex.Message}";
            }

            return Page();
        }

        public class CustomerRegistrationDto
        {
            public string FullName { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public string IdNumber { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string PhoneNumber { get; set; } = string.Empty;
            public string SecurityQuestion { get; set; } = string.Empty;
            public string SecurityAnswer { get; set; } = string.Empty;
        }
    }
}
