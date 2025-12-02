using BillionBankAPI.Models;   
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Identity.Client;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace BillionBankWeb.Pages
{
    public class AccountDetailsModel : PageModel
    {
        private readonly HttpClient _httpClient;

        public AccountDetailsModel(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient();
        }

        [BindProperty(SupportsGet = true)]
        public int AccountId { get; set; }

        public Account Account { get; set; }

        public async Task OnGetAsync()
        {

            string apiUrl = $"https://localhost:7216/api/accounts/details/{AccountId}";



            Account = await _httpClient.GetFromJsonAsync<Account>(apiUrl);
        }
    }
}
