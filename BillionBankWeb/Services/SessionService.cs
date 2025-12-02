using Microsoft.AspNetCore.Http;

namespace BillionBankWeb.Services
{
    public static class SessionService
    {
        private const string CustomerIdKey = "CustomerID";
        private const string CustomerNameKey = "CustomerName";
        private const string CustomerEmailKey = "CustomerEmail";

        public static void SetCustomerSession(HttpContext context, int customerId, string customerName, string customerEmail)
        {
            context.Session.SetInt32(CustomerIdKey, customerId);
            context.Session.SetString(CustomerNameKey, customerName);
            context.Session.SetString(CustomerEmailKey, customerEmail);
        }

        public static int? GetCustomerId(HttpContext context)
        {
            return context.Session.GetInt32(CustomerIdKey);
        }

        public static string GetCustomerName(HttpContext context)
        {
            return context.Session.GetString(CustomerNameKey) ?? string.Empty;
        }

        public static string GetCustomerEmail(HttpContext context)
        {
            return context.Session.GetString(CustomerEmailKey) ?? string.Empty;
        }

        public static bool IsLoggedIn(HttpContext context)
        {
            return GetCustomerId(context).HasValue;
        }

        public static void ClearSession(HttpContext context)
        {
            context.Session.Clear();
        }
    }
}

