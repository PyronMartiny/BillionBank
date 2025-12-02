using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using BillionBankWeb.Services;

namespace BillionBankWeb.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public IndexModel(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        [BindProperty]
        public LoginRequest LoginRequest { get; set; } = new LoginRequest();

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
            var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/customers/login";

            var loginDto = new
            {
                Email = LoginRequest.Email,
                Password = LoginRequest.Password
            };

            var json = JsonSerializer.Serialize(loginDto);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    
                    LoginResponse? loginResponse = null;
                    try
                    {
                        loginResponse = JsonSerializer.Deserialize<LoginResponse>(responseContent, new JsonSerializerOptions 
                        { 
                            PropertyNameCaseInsensitive = true 
                        });
                    }
                    catch { }
                    
                    if (loginResponse != null && loginResponse.CustomerID > 0 && !string.IsNullOrEmpty(loginResponse.Email))
                    {
                        SessionService.SetCustomerSession(HttpContext, loginResponse.CustomerID, loginResponse.FullName ?? "", loginResponse.Email);

                        return RedirectToPage("/Accounts", new { message = "loggedin" });
                    }
                    else
                    {
                        try
                        {
                            var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                            
                            int customerId = 0;
                            string fullName = "";
                            string email = "";

                            if (result.TryGetProperty("CustomerID", out var customerIdElement) || 
                                result.TryGetProperty("customerID", out customerIdElement) ||
                                result.TryGetProperty("customerId", out customerIdElement))
                            {
                                if (customerIdElement.ValueKind == JsonValueKind.Number)
                                    customerId = customerIdElement.GetInt32();
                                else if (customerIdElement.ValueKind == JsonValueKind.String)
                                    int.TryParse(customerIdElement.GetString(), out customerId);
                            }
                            
                            if (result.TryGetProperty("FullName", out var fullNameElement) || 
                                result.TryGetProperty("fullName", out fullNameElement))
                                fullName = fullNameElement.GetString() ?? "";
                            
                            if (result.TryGetProperty("Email", out var emailElement) || 
                                result.TryGetProperty("email", out emailElement))
                                email = emailElement.GetString() ?? "";

                            if (customerId > 0 && !string.IsNullOrEmpty(email))
                            {
                                SessionService.SetCustomerSession(HttpContext, customerId, fullName, email);
                                return RedirectToPage("/Accounts", new { message = "loggedin" });
                            }
                        }
                        catch { }
                        
                        ErrorMessage = $"Login successful, but unable to parse response. Response: {responseContent.Substring(0, Math.Min(300, responseContent.Length))}";
                    }
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    ErrorMessage = "Invalid email or password. Please try again.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"An error occurred during login: {ex.Message}";
            }

            return Page();
        }
    }

    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginResponse
    {
        public int CustomerID { get; set; }
        public string? FullName { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? Message { get; set; }
    }
}
