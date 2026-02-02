namespace CurrencyTracker.Models
{
    public class CurrencyRate
    {
        public string Symbol { get; set; }
        public double Rate { get; set; }
        public DateTime Date { get; set; }
        public string CurrencyName { get; set; }
    }
}
