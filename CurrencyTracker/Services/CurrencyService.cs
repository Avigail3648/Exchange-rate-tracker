using CurrencyTracker.Models;
using CurrencyTracker.Repositories;
using Microsoft.Extensions.Caching.Memory;
using System.Xml.Linq;
namespace CurrencyTracker.Services
{
    public class CurrencyService
    {
        private readonly CurrencyRepository _repository;
        private readonly IMemoryCache _cache;

        public CurrencyService(CurrencyRepository repository, IMemoryCache cache)
        {
            _repository = repository;
            _cache = cache;
        }

        public async Task<List<CurrencyRate>> GetRatesByPeriodAsync(string period)
        {
            string cacheKey = $"rates_{period}";

            if (_cache.TryGetValue(cacheKey, out List<CurrencyRate> cachedData))
            {
                return cachedData;
            }


            var endDate = DateTime.Today;
            var startDate = CalculateStartDate(period);
            var xmlContent = await _repository.GetRawXmlDataAsync(startDate, endDate);
            var rates = ParseXml(xmlContent);
            var finalData = FillMissingDates(rates, startDate, endDate, period);

            var cacheOptions = new MemoryCacheEntryOptions();
            var now = DateTime.Now;
            var day = now.DayOfWeek;

            bool isUpdateWindow =
                (day != DayOfWeek.Friday && day != DayOfWeek.Saturday && now.TimeOfDay >= new TimeSpan(15, 15, 0) && now.TimeOfDay <= new TimeSpan(17, 0, 0)) ||
                (day == DayOfWeek.Friday && now.TimeOfDay >= new TimeSpan(12, 15, 0) && now.TimeOfDay <= new TimeSpan(13, 30, 0));

            if (isUpdateWindow)
            {
                cacheOptions.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            }
            else
            {
                var expiration = now.AddHours(3);

                var updateStartTime = new DateTime(now.Year, now.Month, now.Day, 15, 30, 0);

                if (now < updateStartTime && expiration > updateStartTime)
                {
                    cacheOptions.AbsoluteExpiration = updateStartTime;
                }
                else
                {
                    cacheOptions.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(3);
                }
            }
            _cache.Set(cacheKey, finalData, cacheOptions);
            return finalData;
        }


        private DateTime CalculateStartDate(string period) => period switch
        {
            "week" => DateTime.Today.AddDays(-7),
            "month" => DateTime.Today.AddMonths(-1),
            "halfyear" => DateTime.Today.AddMonths(-6),
            "year" => DateTime.Today.AddYears(-1),
            _ => DateTime.Today.AddDays(-7)
        };

        private List<CurrencyRate> ParseXml(string xmlContent)
        {
            var rates = new List<CurrencyRate>();
            var doc = XDocument.Parse(xmlContent);

            var currencyMap = new Dictionary<string, string> {
        { "RER_USD_ILS", "דולר ארה\"ב" },
        { "RER_GBP_ILS", "לירה שטרלינג" },
        { "RER_SEK_ILS", "כתר שוודי" },
        { "RER_CHF_ILS", "פרנק שוויצרי" }
        };

            foreach (var series in doc.Descendants("Series"))
            {
                var code = series.Attribute("SERIES_CODE")?.Value;
                if (code != null && currencyMap.ContainsKey(code))
                {
                    foreach (var obs in series.Elements("Obs"))
                    {
                        rates.Add(new CurrencyRate
                        {
                            Symbol = code,
                            CurrencyName = currencyMap[code],
                            Date = DateTime.Parse(obs.Attribute("TIME_PERIOD").Value),
                            Rate = double.Parse(obs.Attribute("OBS_VALUE").Value)
                        });
                    }
                }
            }
            return rates;
        }

        private List<CurrencyRate> FillMissingDates(List<CurrencyRate> rawRates, DateTime start, DateTime end, string period)
        {
            var finalResult = new List<CurrencyRate>();
            var symbols = rawRates.Select(r => r.Symbol).Distinct();

            foreach (var symbol in symbols)
            {
                var currencyRates = rawRates.Where(r => r.Symbol == symbol).OrderBy(r => r.Date).ToList();
                if (!currencyRates.Any()) continue;

                var currentName = currencyRates.First().CurrencyName;
                double lastKnownRate = currencyRates.First().Rate;

                for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
                {
                    var rateForDay = currencyRates.FirstOrDefault(r => r.Date.Date == date);

                    if (rateForDay != null)
                    {
                        lastKnownRate = rateForDay.Rate; 
                        finalResult.Add(rateForDay);
                    }
                    else
                    {
                        finalResult.Add(new CurrencyRate
                        {
                            Symbol = symbol,
                            CurrencyName = currentName,
                            Date = date,
                            Rate = lastKnownRate
                        });
                    }
                }
            }

            if (period == "halfyear" || period == "year")
            {
                finalResult = finalResult
                    .GroupBy(r => new { r.Symbol, r.Date.Year, r.Date.Month })
                    .Select(g => g.OrderByDescending(r => r.Date).First())
                    .ToList();
            }
            return finalResult.OrderBy(r => r.Date).ToList();
        }
    }
}
