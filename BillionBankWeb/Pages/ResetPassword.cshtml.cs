using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace BillionBankWeb.Pages
{
    public class ResetPasswordModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public ResetPasswordModel(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        [BindProperty]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        public string SecurityAnswer { get; set; } = string.Empty;

        [BindProperty]
        public string NewPassword { get; set; } = string.Empty;

        public string? SecurityQuestion { get; set; }
        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }
        public bool ShowSecurityQuestion { get; set; } = false;
        public bool ShowPasswordForm { get; set; } = false;
        public bool ShowSapsMessage { get; set; } = false;
        public int RemainingAttempts { get; set; } = 3;

        public async Task OnGetAsync()
        {
            var email = HttpContext.Session.GetString("ResetPassword_Email");
            var attempts = HttpContext.Session.GetInt32("ResetPassword_Attempts") ?? 0;

            if (!string.IsNullOrEmpty(email) && attempts < 3)
            {
                Email = email;
                var loaded = await LoadSecurityQuestion();
                if (loaded && !string.IsNullOrEmpty(SecurityQuestion))
                {
                    ShowSecurityQuestion = true;
                    RemainingAttempts = 3 - attempts;
                }
                else
                {
                    if (string.IsNullOrEmpty(ErrorMessage))
                    {
                        ErrorMessage = "Unable to load security question. Please try again.";
                    }
                }
            }
            else if (attempts >= 3)
            {
                ShowSapsMessage = true;
                Email = email ?? "";
            }
        }

        public async Task<IActionResult> OnPostGetQuestionAsync()
        {
            if (string.IsNullOrWhiteSpace(Email))
            {
                ErrorMessage = "Please enter your email address.";
                return Page();
            }

            HttpContext.Session.SetString("ResetPassword_Email", Email);
            HttpContext.Session.SetInt32("ResetPassword_Attempts", 0);

            var loaded = await LoadSecurityQuestion();

            if (loaded && !string.IsNullOrEmpty(SecurityQuestion))
            {
                ShowSecurityQuestion = true;
                RemainingAttempts = 3;
                ErrorMessage = null;
            }
            else if (!loaded)
            {
                if (string.IsNullOrEmpty(ErrorMessage))
                {
                    ErrorMessage = "Unable to retrieve security question. Please check your email address and try again.";
                }
                ShowSecurityQuestion = false;
            }
            else
            {
                ErrorMessage = "Security question not found for this email address.";
                ShowSecurityQuestion = false;
            }

            return Page();
        }

        public async Task<IActionResult> OnPostVerifyAnswerAsync()
        {
            var email = HttpContext.Session.GetString("ResetPassword_Email");
            var attempts = HttpContext.Session.GetInt32("ResetPassword_Attempts") ?? 0;

            if (string.IsNullOrEmpty(email))
            {
                return RedirectToPage();
            }

            Email = email;

            if (attempts >= 3)
            {
                ShowSapsMessage = true;
                ShowSecurityQuestion = false;
                return Page();
            }

            if (string.IsNullOrWhiteSpace(SecurityAnswer))
            {
                ErrorMessage = "Please enter your security answer.";
                var loaded = await LoadSecurityQuestion();
                if (loaded && !string.IsNullOrEmpty(SecurityQuestion))
                {
                    ShowSecurityQuestion = true;
                }
                RemainingAttempts = 3 - attempts;
                return Page();
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                var verifyUrl = $"{_configuration["ApiSettings:BaseUrl"]}/customers/verify-security-answer";
                
                var verifyDto = new
                {
                    Email = email,
                    SecurityAnswer = SecurityAnswer
                };

                var verifyJson = JsonSerializer.Serialize(verifyDto);
                var verifyContent = new StringContent(verifyJson, Encoding.UTF8, "application/json");
                var verifyResponse = await client.PostAsync(verifyUrl, verifyContent);

                if (verifyResponse.IsSuccessStatusCode)
                {
                    ShowPasswordForm = true;
                    ShowSecurityQuestion = false;
                    ErrorMessage = null;
                    HttpContext.Session.SetString("ResetPassword_VerifiedAnswer", SecurityAnswer);
                    HttpContext.Session.SetInt32("ResetPassword_Attempts", 0);
                }
                else
                {
                    attempts++;
                    HttpContext.Session.SetInt32("ResetPassword_Attempts", attempts);
                    RemainingAttempts = 3 - attempts;

                    if (attempts >= 3)
                    {
                        ShowSapsMessage = true;
                        ShowSecurityQuestion = false;
                    }
                    else
                    {
                        ErrorMessage = $"Incorrect answer. {RemainingAttempts} attempt(s) remaining. Trying again...";
                        var loaded = await LoadSecurityQuestion();
                        if (loaded && !string.IsNullOrEmpty(SecurityQuestion))
                        {
                            ShowSecurityQuestion = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"An error occurred: {ex.Message}";
                var loaded = await LoadSecurityQuestion();
                if (loaded && !string.IsNullOrEmpty(SecurityQuestion))
                {
                    ShowSecurityQuestion = true;
                }
            }

            return Page();
        }

        public async Task<IActionResult> OnPostResetPasswordAsync()
        {
            var email = HttpContext.Session.GetString("ResetPassword_Email");
            var verifiedAnswer = HttpContext.Session.GetString("ResetPassword_VerifiedAnswer");

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(verifiedAnswer))
            {
                ErrorMessage = "Security answer verification expired. Please start over.";
                HttpContext.Session.Clear();
                return Page();
            }

            Email = email;

            if (string.IsNullOrWhiteSpace(NewPassword))
            {
                ErrorMessage = "Please enter a new password.";
                ShowPasswordForm = true;
                return Page();
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/customers/reset-password";

                var resetDto = new
                {
                    Email = email,
                    SecurityAnswer = verifiedAnswer,
                    NewPassword = NewPassword
                };

                var json = JsonSerializer.Serialize(resetDto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    SuccessMessage = "Password reset successful! You can now login with your new password.";
                    HttpContext.Session.Clear();
                    Email = string.Empty;
                    NewPassword = string.Empty;
                    ShowPasswordForm = false;
                }
                else
                {
                    ErrorMessage = "Failed to reset password. Please try again.";
                    ShowPasswordForm = true;
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"An error occurred: {ex.Message}";
                ShowPasswordForm = true;
            }

            return Page();
        }

        private async Task<bool> LoadSecurityQuestion()
        {
            var email = HttpContext.Session.GetString("ResetPassword_Email") ?? Email;
            
            if (string.IsNullOrWhiteSpace(email))
            {
                ErrorMessage = "Email address is required.";
                return false;
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = $"{_configuration["ApiSettings:BaseUrl"]}/customers/security-question/{Uri.EscapeDataString(email)}";

                var response = await client.GetAsync(apiUrl);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    
                    JsonElement questionElement;
                    bool found = false;
                    
                    if (result.TryGetProperty("SecurityQuestion", out questionElement))
                    {
                        found = true;
                    }
                    else if (result.TryGetProperty("securityQuestion", out questionElement))
                    {
                        found = true;
                    }
                    else if (result.TryGetProperty("security_question", out questionElement))
                    {
                        found = true;
                    }
                    else if (result.TryGetProperty("Security_Question", out questionElement))
                    {
                        found = true;
                    }
                    else if (result.TryGetProperty("data", out var dataElement) && dataElement.TryGetProperty("SecurityQuestion", out questionElement))
                    {
                        found = true;
                    }
                    else if (result.TryGetProperty("result", out var resultElement) && resultElement.TryGetProperty("SecurityQuestion", out questionElement))
                    {
                        found = true;
                    }
                    
                    if (found)
                    {
                        SecurityQuestion = questionElement.GetString();
                        if (string.IsNullOrEmpty(SecurityQuestion))
                        {
                            ErrorMessage = "Security question not found for this account. Please contact support.";
                            return false;
                        }
                        return true;
                    }
                    else
                    {
                        var displayContent = responseContent.Length > 200 
                            ? responseContent.Substring(0, 200) + "..." 
                            : responseContent;
                        ErrorMessage = $"Security question not found in response. Please check the API response format. Response: {displayContent}";
                        return false;
                    }
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    ErrorMessage = "No account found with this email address.";
                    return false;
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    try
                    {
                        var errorResult = JsonSerializer.Deserialize<JsonElement>(errorContent);
                        if (errorResult.TryGetProperty("detail", out var detailElement))
                        {
                            ErrorMessage = detailElement.GetString() ?? "Security question not found for this account.";
                        }
                        else if (errorResult.TryGetProperty("title", out var titleElement))
                        {
                            ErrorMessage = titleElement.GetString() ?? "Security question not found for this account.";
                        }
                        else if (errorResult.TryGetProperty("message", out var messageElement))
                        {
                            ErrorMessage = messageElement.GetString() ?? "Security question not found for this account.";
                        }
                        else if (errorResult.TryGetProperty("Message", out messageElement))
                        {
                            ErrorMessage = messageElement.GetString() ?? "Security question not found for this account.";
                        }
                        else
                        {
                            ErrorMessage = errorContent ?? "Security question not found for this account. Please contact support.";
                        }
                    }
                    catch
                    {
                        ErrorMessage = !string.IsNullOrWhiteSpace(errorContent) 
                            ? errorContent 
                            : "Security question not found for this account. Please contact support.";
                    }
                    return false;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    ErrorMessage = $"Unable to retrieve security question. Please try again.";
                    return false;
                }
            }
            catch (HttpRequestException)
            {
                ErrorMessage = $"Unable to connect to the server. Please check your connection and try again.";
                return false;
            }
            catch (Exception ex)
            {
                ErrorMessage = $"An error occurred while retrieving your security question: {ex.Message}";
                return false;
            }
        }
    }
}
