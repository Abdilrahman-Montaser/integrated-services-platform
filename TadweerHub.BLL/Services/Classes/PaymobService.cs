using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.BLL.Settings;
using TadweerHub.DAL.Entities;

namespace TadweerHub.BLL.Services.Classes
{
    public class PaymobService : IPaymobService
    {
        private readonly HttpClient _httpClient;
        private readonly PaymobSettings _settings;

        public PaymobService(HttpClient httpClient, PaymobSettings settings)
        {
            _httpClient = httpClient;
            _settings = settings;
        }

        public async Task<string> CreatePaymentUrlAsync(User user, int merchantOrderId, decimal amountEgp)
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiKey) || _settings.IntegrationId <= 0 || _settings.IframeId <= 0)
                throw new InvalidOperationException("إعدادات بوابة الدفع Paymob غير مكتملة في appsettings.json.");

            // Paymob بيتعامل بالقروش (Cents)، فبنضرب المبلغ في 100
            int amountCents = (int)Math.Round(amountEgp * 100m);

            // [1] المكالمة الأولى: مصادقة التاجر والحصول على Auth Token
            var authResponse = await _httpClient.PostAsJsonAsync(
                $"{_settings.BaseUrl}/auth/tokens",
                new { api_key = _settings.ApiKey });

            if (!authResponse.IsSuccessStatusCode)
                throw new InvalidOperationException("تعذر الاتصال ببوابة الدفع Paymob (خطأ مصادقة).");

            var authJson = await authResponse.Content.ReadFromJsonAsync<JsonElement>();
            string authToken = authJson.GetProperty("token").GetString()
                ?? throw new InvalidOperationException("لم يتم استلام رمز المصادقة من Paymob.");

            // [2] المكالمة الثانية: تسجيل الطلب في Paymob وربطه برقم حركتنا (merchantOrderId)
            var orderResponse = await _httpClient.PostAsJsonAsync(
                $"{_settings.BaseUrl}/ecommerce/orders",
                new
                {
                    auth_token = authToken,
                    delivery_needed = "false",
                    amount_cents = amountCents.ToString(),
                    currency = "EGP",
                    merchant_order_id = merchantOrderId.ToString(),
                    items = Array.Empty<object>()
                });

            if (!orderResponse.IsSuccessStatusCode)
                throw new InvalidOperationException("تعذر تسجيل عملية الشحن لدى Paymob.");

            var orderJson = await orderResponse.Content.ReadFromJsonAsync<JsonElement>();
            long paymobOrderId = orderJson.GetProperty("id").GetInt64();

            // [3] المكالمة الثالثة: طلب مفتاح الدفع (Payment Key) لفتح شاشة البطاقة
            // ملحوظة: Paymob بيشترط وجود كل حقول billing_data الـ 13 حتى لو قيمتها "NA"
            var names = (user.FullName ?? "Tadweer Workshop").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            string firstName = names.Length > 0 ? names[0] : "Workshop";
            string lastName = names.Length > 1 ? names[1] : "User";

            var keyResponse = await _httpClient.PostAsJsonAsync(
                $"{_settings.BaseUrl}/acceptance/payment_keys",
                new
                {
                    auth_token = authToken,
                    amount_cents = amountCents.ToString(),
                    expiration = 3600,
                    order_id = paymobOrderId.ToString(),
                    currency = "EGP",
                    integration_id = _settings.IntegrationId,
                    billing_data = new
                    {
                        apartment = "NA",
                        email = string.IsNullOrWhiteSpace(user.Email) ? "workshop@tadweer.hub" : user.Email,
                        floor = "NA",
                        first_name = firstName,
                        street = "Cairo Industrial Zone",
                        building = "NA",
                        phone_number = string.IsNullOrWhiteSpace(user.PhoneNumber) ? "+201000000000" : user.PhoneNumber,
                        shipping_method = "NA",
                        postal_code = "NA",
                        city = "Cairo",
                        country = "EG",
                        last_name = lastName,
                        state = "Cairo"
                    }
                });

            if (!keyResponse.IsSuccessStatusCode)
                throw new InvalidOperationException("تعذر إنشاء رابط الدفع من Paymob.");

            var keyJson = await keyResponse.Content.ReadFromJsonAsync<JsonElement>();
            string paymentToken = keyJson.GetProperty("token").GetString()
                ?? throw new InvalidOperationException("لم يتم استلام مفتاح الدفع من Paymob.");

            // [4] تجميع رابط شاشة الدفع النهائية
            return $"{_settings.BaseUrl}/acceptance/iframes/{_settings.IframeId}?payment_token={paymentToken}";
        }

        public bool VerifyHmac(IDictionary<string, string> queryParams)
        {
            if (string.IsNullOrWhiteSpace(_settings.HmacSecret))
                return false;

            if (!queryParams.TryGetValue("hmac", out var receivedHmac) || string.IsNullOrWhiteSpace(receivedHmac))
                return false;

            // Paymob بيجمع قيم الـ 20 مفتاح دول بالترتيب الأبجدي ده بالظبط ويشفرهم بـ HMAC-SHA512
            string[] keys =
            {
                "amount_cents",
                "created_at",
                "currency",
                "error_occured",
                "has_parent_transaction",
                "id",
                "integration_id",
                "is_3d_secure",
                "is_auth",
                "is_capture",
                "is_refunded",
                "is_standalone_payment",
                "is_voided",
                "order",
                "owner",
                "pending",
                "source_data.pan",
                "source_data.sub_type",
                "source_data.type",
                "success"
            };

            var sb = new StringBuilder();
            foreach (var key in keys)
            {
                queryParams.TryGetValue(key, out var val);
                sb.Append(val ?? "");
            }

            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(_settings.HmacSecret));
            var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
            var calculatedHmac = Convert.ToHexString(hashBytes).ToLowerInvariant();

            // لو التوقيع اللي حسبناه طابق التوقيع اللي جاي في الرابط -> الرد سليم 100% ومحدش لعب فيه
            return string.Equals(calculatedHmac, receivedHmac.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}