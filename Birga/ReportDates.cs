using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Web.Script.Serialization;

namespace Birga
{
    /// <summary>
    /// Publication of quarterly results
    /// </summary>
    internal struct Report
    {
        public DateTime Date;
        /// <summary>
        /// Published after the market closed, so the price reacts on the next day
        /// </summary>
        public bool IsAfterClose;
    }

    /// <summary>
    /// Dates of company reports. They are kept in a text file next to the charts: Stock,Date,AfterClose
    /// </summary>
    internal class ReportDates
    {
        public const string FileName = "report-dates.txt"; // not csv, otherwise it looks like a chart

        private const string FileHeader = "Stock,Date,AfterClose";
        private const string CompanyNumbersUrl = "https://raw.githubusercontent.com/jadchaar/sec-cik-mapper/main/mappings/stocks/ticker_to_cik.json";
        private const string FilingsUrl = "https://data.sec.gov/submissions/";
        private const string UserAgent = "stock-chart-scanner/1.0";
        private const string FirstDate = "2010-01-01";
        private const int RequestIntervalMs = 200; // SEC allows 10 requests a second, use half of it

        private readonly Dictionary<string, List<Report>> _reports = new Dictionary<string, List<Report>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Reports of the stock from the oldest one, an empty list when they are unknown
        /// </summary>
        public List<Report> Get(string stock)
        {
            List<Report> result;
            return _reports.TryGetValue(stock, out result) ? result : new List<Report>();
        }

        public static ReportDates Load(string folder)
        {
            ReportDates result = new ReportDates();
            string file = Path.Combine(folder, FileName);
            if (!File.Exists(file))
            {
                return result;
            }
            foreach (string line in File.ReadLines(file))
            {
                string[] parts = line.Split(',');
                DateTime date;
                if (parts.Length == 3 && DateTime.TryParseExact(parts[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                {
                    result.Add(parts[0], new[] { new Report { Date = date, IsAfterClose = parts[2].Trim() == "1" } });
                }
            }
            return result;
        }

        private void Save(string folder)
        {
            string file = Path.Combine(folder, FileName);
            string temporary = file + ".tmp";
            // Write to another file first, so a failure does not damage the existing one
            File.WriteAllLines(temporary, new[] { FileHeader }.Concat(
                _reports.OrderBy(r => r.Key, StringComparer.Ordinal).SelectMany(r => r.Value.Select(report =>
                    string.Format(CultureInfo.InvariantCulture, "{0},{1:yyyy-MM-dd},{2}", r.Key, report.Date, report.IsAfterClose ? 1 : 0)))));
            File.Copy(temporary, file, true);
            File.Delete(temporary);
        }

        private void Add(string stock, IEnumerable<Report> reports)
        {
            _reports[stock] = Get(stock).Concat(reports)
                .GroupBy(r => r.Date).Select(g => g.First()).OrderBy(r => r.Date).ToList();
        }

        /// <summary>
        /// Download new dates from SEC, the US regulator companies report to, and save them.
        /// What is already downloaded stays when something fails
        /// </summary>
        public static ReportDates Update(string folder, IList<string> stocks, Action<string> log, Action<int> onProgress)
        {
            ReportDates result = Load(folder);
            List<string> unknown = new List<string>();
            List<string> failed = new List<string>();
            using (HttpClient client = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate }))
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
                var numbers = new Dictionary<string, object>(Download(client, CompanyNumbersUrl), StringComparer.OrdinalIgnoreCase);
                try
                {
                    for (int i = 0; i < stocks.Count; ++i)
                    {
                        onProgress((i + 1) * 100 / stocks.Count);
                        object number;
                        if (!numbers.TryGetValue(stocks[i], out number))
                        {
                            unknown.Add(stocks[i]);
                            continue;
                        }
                        try
                        {
                            List<Report> reports = DownloadReports(client, stocks[i], Convert.ToInt64(number, CultureInfo.InvariantCulture), result.Get(stocks[i]).Count == 0);
                            if (reports.Count > 0) result.Add(stocks[i], reports);
                            else if (result.Get(stocks[i]).Count == 0) unknown.Add(stocks[i]);
                        }
                        catch (Exception ex) when (!(ex is AccessDeniedException))
                        {
                            failed.Add(stocks[i]);
                        }
                    }
                }
                catch (AccessDeniedException)
                {
                    log("SEC has limited the access. Try again later, the dates received so far are saved.");
                }
                finally
                {
                    result.Save(folder);
                }
            }
            LogStocks(log, "No report dates for", unknown);
            LogStocks(log, "Failed to download report dates for", failed);
            return result;
        }

        private static void LogStocks(Action<string> log, string text, List<string> stocks)
        {
            const int shown = 10;
            if (stocks.Count > 0)
            {
                log(string.Format("{0} {1} stock(s): {2}{3}", text, stocks.Count, string.Join(", ", stocks.Take(shown)), stocks.Count > shown ? "..." : ""));
            }
        }

        private class AccessDeniedException : Exception
        {
            public AccessDeniedException() : base("The server has limited the access. Try again later.")
            {
            }
        }

        private static Dictionary<string, object> Download(HttpClient client, string url)
        {
            Thread.Sleep(RequestIntervalMs);
            using (HttpResponseMessage response = client.GetAsync(url).GetAwaiter().GetResult())
            {
                if (response.StatusCode == HttpStatusCode.Forbidden || (int)response.StatusCode == 429)
                {
                    throw new AccessDeniedException();
                }
                response.EnsureSuccessStatusCode();
                string text = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                return (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(text);
            }
        }

        private static List<Report> DownloadReports(HttpClient client, string stock, long number, bool isFull)
        {
            var company = Download(client, string.Format(CultureInfo.InvariantCulture, "{0}CIK{1:D10}.json", FilingsUrl, number));
            string[] tickers = ((IEnumerable)company["tickers"]).Cast<object>().Select(t => Convert.ToString(t).Replace('.', '-')).ToArray();
            if (tickers.Length > 0 && !tickers.Contains(stock, StringComparer.OrdinalIgnoreCase))
            {
                return new List<Report>(); // the number belongs to another company now
            }
            var filings = (Dictionary<string, object>)company["filings"];
            List<Report> result = ReadReports((Dictionary<string, object>)filings["recent"]);
            if (isFull)
            {
                foreach (Dictionary<string, object> file in (IEnumerable)filings["files"])
                {
                    if (string.CompareOrdinal((string)file["filingTo"], FirstDate) >= 0)
                    {
                        result.AddRange(ReadReports(Download(client, FilingsUrl + (string)file["name"])));
                    }
                }
            }
            return result;
        }

        private static List<Report> ReadReports(Dictionary<string, object> filings)
        {
            object[] forms = (object[])filings["form"];
            object[] items = (object[])filings["items"];
            object[] times = (object[])filings["acceptanceDateTime"];
            TimeZoneInfo newYork = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
            List<Report> result = new List<Report>();
            for (int i = 0; i < forms.Length; ++i)
            {
                // Form 8-K with item 2.02 is "Results of Operations and Financial Condition"
                if ((string)forms[i] != "8-K" || !Convert.ToString(items[i]).Split(',').Contains("2.02"))
                {
                    continue;
                }
                DateTime utc = DateTime.Parse((string)times[i], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
                DateTime local = TimeZoneInfo.ConvertTimeFromUtc(utc, newYork);
                result.Add(new Report { Date = local.Date, IsAfterClose = local.Hour >= 16 });
            }
            return result;
        }
    }
}
