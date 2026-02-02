namespace CurrencyTracker.Repositories
{
    public class CurrencyRepository
    {
        private readonly HttpClient _httpClient;
        public CurrencyRepository()
        {
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        }
        public async Task<string> GetRawXmlDataAsync(DateTime start, DateTime end)
        {
            string url = $"https://edge.boi.gov.il/FusionEdgeServer/sdmx/v2/data/dataflow/BOI.STATISTICS/EXR/1.0?startperiod={start:yyyy-MM-dd}&endperiod={end:yyyy-MM-dd}";
            return await _httpClient.GetStringAsync(url);
        }
    }
}
