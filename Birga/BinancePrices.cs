using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Birga
{
    /// <summary>
    /// Daily prices of coins in USDT from the public data of Binance, one csv file for each coin.
    /// Coins which are not traded any more are kept too: without them the results of the model look better than they are
    /// </summary>
    internal static class BinancePrices
    {
        private const string MarkerName = "binance.txt"; // shows that the folder is filled by this class
        private const string Url = "https://data-api.binance.vision/api/v3/";
        private const string UserAgent = "stock-chart-scanner/1.0";
        private const string QuoteAsset = "USDT";
        private const string FileHeader = "Date,Open,High,Low,Close,Volume";
        private const string DateFormat = "yyyy-MM-dd";
        private const int MaxBarsInAnswer = 1000;
        private const int Threads = 4;
        private const int MinBars = FeatureBuilder.MinBars + 1; // a shorter chart cannot be estimated
        private const double MinTypicalChange = 0.007; // currencies and gold move less than this in a day

        private static readonly DateTime UnixStart = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly string[] Wrapped = { "WBTC", "WBETH", "BNSOL" }; // copies of other coins
        // Such files cannot be created in Windows
        private static readonly Regex ReservedName = new Regex("^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])$");
        private static readonly Regex CoinName = new Regex("^[A-Z0-9]+$");
        private static readonly Regex Leveraged = new Regex("^(.+?)(UP|DOWN|BULL|BEAR)$");

        private class Bar
        {
            public DateTime Date;
            public string Line;
            public double Close;
        }

        private class AccessDeniedException : Exception
        {
        }

        public static bool IsCryptoFolder(string folder)
        {
            return !string.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder, MarkerName));
        }

        /// <summary>
        /// Download new bars. What is already downloaded stays when something fails
        /// </summary>
        public static void Update(string folder, Action<string> log, Action<int> onProgress)
        {
            if (!IsCryptoFolder(folder) && Directory.EnumerateFiles(folder, "*.csv").Any())
            {
                throw new InvalidOperationException("Crypto prices are not saved to " + folder + ", because it has other charts.");
            }

            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                MaxConnectionsPerServer = Threads
            };
            using (HttpClient client = new HttpClient(handler))
            {
                client.Timeout = TimeSpan.FromSeconds(60);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
                Dictionary<string, bool> coins;
                DateTime today;
                try
                {
                    coins = DownloadCoins(client, out today);
                }
                catch (AccessDeniedException)
                {
                    throw new InvalidOperationException("Binance does not give access now. Try again later.");
                }
                File.WriteAllText(Path.Combine(folder, MarkerName),
                    "Daily prices of coins in USDT from Binance. BIRGA updates the csv files in this folder.\r\n");

                ConcurrentBag<string> failed = new ConcurrentBag<string>();
                int done = 0, updated = 0, isDenied = 0;
                Parallel.ForEach(coins, new ParallelOptions { MaxDegreeOfParallelism = Threads }, (coin, state) =>
                {
                    try
                    {
                        if (UpdateCoin(client, folder, coin.Key, coin.Value, today))
                        {
                            Interlocked.Increment(ref updated);
                        }
                    }
                    catch (AccessDeniedException)
                    {
                        Interlocked.Exchange(ref isDenied, 1);
                        state.Stop();
                    }
                    catch (Exception)
                    {
                        failed.Add(coin.Key);
                    }
                    onProgress(Interlocked.Increment(ref done) * 100 / coins.Count);
                });

                log(string.Format("Prices of {0} coin(s) are updated.", updated));
                if (isDenied != 0)
                {
                    log("Binance has limited the access. Try again later, the prices received so far are saved.");
                }
                if (!failed.IsEmpty)
                {
                    log(string.Format("Failed to download {0} coin(s): {1}{2}", failed.Count, string.Join(", ", failed.Take(10)), failed.Count > 10 ? "..." : ""));
                }
            }
        }

        /// <summary>
        /// Coins with a flag whether they are traded now
        /// </summary>
        private static Dictionary<string, bool> DownloadCoins(HttpClient client, out DateTime today)
        {
            var info = (Dictionary<string, object>)Download(client, "exchangeInfo?permissions=SPOT");
            // The clock of this computer can be wrong
            today = UnixStart.AddMilliseconds(Convert.ToInt64(info["serverTime"])).Date;
            var result = ((object[])info["symbols"]).Cast<Dictionary<string, object>>()
                .Where(s => (string)s["quoteAsset"] == QuoteAsset)
                .ToDictionary(s => (string)s["baseAsset"], s => (string)s["status"] == "TRADING");
            // BTCUP and BTCDOWN are funds on BTC, but JUP is a coin: there is no coin J
            return result.Where(c => CoinName.IsMatch(c.Key) && !ReservedName.IsMatch(c.Key) && !Wrapped.Contains(c.Key)
                    && !(Leveraged.IsMatch(c.Key) && result.ContainsKey(Leveraged.Match(c.Key).Groups[1].Value)))
                .ToDictionary(c => c.Key, c => c.Value);
        }

        private static bool UpdateCoin(HttpClient client, string folder, string coin, bool isTraded, DateTime today)
        {
            string file = Path.Combine(folder, coin + ".csv");
            if (File.Exists(file))
            {
                string[] lines = File.ReadAllLines(file);
                DateTime last;
                if (!isTraded)
                {
                    return false; // nothing new
                }
                if (DateTime.TryParseExact(lines.Last().Split(',')[0], DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out last))
                {
                    if (last >= today.AddDays(-1))
                    {
                        return false;
                    }
                    List<Bar> added = DownloadBars(client, coin, last.AddDays(1), today);
                    if (added.Count == 0)
                    {
                        return false;
                    }
                    if (added[0].Date == last.AddDays(1) && FindParts(added).Count == 1)
                    {
                        Save(file, lines.Concat(added.Select(b => b.Line)));
                        return true;
                    }
                }
                // There is a gap, so read everything again
            }

            List<Bar> bars = DownloadBars(client, coin, UnixStart, today);
            if (bars.Count < MinBars || TypicalChange(bars) < MinTypicalChange)
            {
                return false;
            }
            bool isSaved = false;
            List<List<Bar>> parts = FindParts(bars);
            for (int i = 0; i < parts.Count; ++i)
            {
                if (parts[i].Count >= MinBars)
                {
                    string name = i == parts.Count - 1 ? coin : string.Format("{0}-{1}", coin, i + 1);
                    Save(Path.Combine(folder, name + ".csv"), new[] { FileHeader }.Concat(parts[i].Select(b => b.Line)));
                    isSaved = true;
                }
            }
            return isSaved;
        }

        /// <summary>
        /// Split bars where trading was stopped: after it the same name can belong to a new coin with another price
        /// </summary>
        private static List<List<Bar>> FindParts(List<Bar> bars)
        {
            List<List<Bar>> result = new List<List<Bar>>();
            foreach (Bar bar in bars)
            {
                if (result.Count == 0 || result.Last().Last().Date.AddDays(1) != bar.Date)
                {
                    result.Add(new List<Bar>());
                }
                result.Last().Add(bar);
            }
            return result;
        }

        private static double TypicalChange(List<Bar> bars)
        {
            double[] changes = Enumerable.Range(1, bars.Count - 1).Select(i => Math.Abs(Math.Log(bars[i].Close / bars[i - 1].Close))).OrderBy(c => c).ToArray();
            return changes[changes.Length / 2];
        }

        private static void Save(string file, IEnumerable<string> lines)
        {
            string temporary = file + ".tmp";
            // Write to another file first, so a failure does not damage the existing one
            File.WriteAllLines(temporary, lines);
            File.Copy(temporary, file, true);
            File.Delete(temporary);
        }

        /// <summary>
        /// Finished daily bars from the date
        /// </summary>
        private static List<Bar> DownloadBars(HttpClient client, string coin, DateTime from, DateTime today)
        {
            List<Bar> result = new List<Bar>();
            for (; ; )
            {
                long start = (long)(DateTime.SpecifyKind(from, DateTimeKind.Utc) - UnixStart).TotalMilliseconds;
                object[] answer = (object[])Download(client, string.Format(CultureInfo.InvariantCulture,
                    "klines?symbol={0}{1}&interval=1d&startTime={2}&limit={3}", coin, QuoteAsset, start, MaxBarsInAnswer));
                foreach (object[] item in answer)
                {
                    DateTime date = UnixStart.AddMilliseconds(Convert.ToInt64(item[0])).Date;
                    from = date.AddDays(1);
                    double close = double.Parse((string)item[4], CultureInfo.InvariantCulture);
                    if (date < today && close > 0) // the bar of today is not finished
                    {
                        // Volume in USDT, so it can be compared between years
                        result.Add(new Bar
                        {
                            Date = date,
                            Close = close,
                            Line = string.Join(",", date.ToString(DateFormat, CultureInfo.InvariantCulture), item[1], item[2], item[3], item[4], item[7])
                        });
                    }
                }
                if (answer.Length < MaxBarsInAnswer)
                {
                    return result;
                }
            }
        }

        private static object Download(HttpClient client, string request)
        {
            using (HttpResponseMessage response = client.GetAsync(Url + request).GetAwaiter().GetResult())
            {
                int code = (int)response.StatusCode;
                if (code == 403 || code == 418 || code == 429 || code == 451)
                {
                    throw new AccessDeniedException();
                }
                response.EnsureSuccessStatusCode();
                string text = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(text);
            }
        }
    }
}
