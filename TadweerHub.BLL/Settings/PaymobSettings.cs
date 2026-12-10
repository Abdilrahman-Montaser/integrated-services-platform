namespace TadweerHub.BLL.Settings
{
    public class PaymobSettings
    {
        public string ApiKey { get; set; } = "";
        public int IntegrationId { get; set; }
        public int IframeId { get; set; }
        public string HmacSecret { get; set; } = "";
        public string BaseUrl { get; set; } = "https://accept.paymob.com/api";
    }
}