<img src="docs/logo.png" alt="BIRGA logo" width="128">

# BIRGA

BIRGA is a Windows desktop app that scans daily stock charts and points out stocks that may soon make a move that is **unusually large for them**. It learns from a folder of CSV files, on your own computer, in seconds.

It does **not** predict whether the price will go up or down. Treat a signal as "worth a look", not as advice to buy or sell.

![BIRGA window: list of stocks with probabilities on the left, chart with signals on the right](docs/screenshot.png)

## What it does

- Trains a model on your charts and shows how it did on data it has not seen
- Estimates every stock in the folder and sorts them by probability
- Marks past signals and company reports on the chart, with volume below the price
- Downloads the dates of company reports from SEC, the US regulator
- Works with crypto too: downloads daily prices of coins from Binance
- Explains what the model has learned
- Remembers the last folder and model, and scans again on start

## Getting started

### Requirements

- 64-bit Windows with .NET Framework 4.7.2 or newer
- Visual Studio with the **.NET desktop development** workload, to build the app

### Build

Open `Birga/Birga.sln` in Visual Studio, select `x64` and press F5. Packages are restored automatically.

Or from the Developer Command Prompt:

```bat
git clone https://github.com/maksym-sydorenko/BIRGA.git
cd BIRGA
msbuild Birga\Birga.sln -restore -p:Configuration=Release -p:Platform=x64
Birga\bin\x64\Release\Birga.exe
```

`dotnet build` does not work for this project.

### Setup

The `Birga.Setup` project makes an installer. Build the solution in the `Release` configuration, or run the command above, and take the result from `Setup/bin`. It installs the app for the current user and does not need administrator rights. The setup is not signed, so Windows may show a warning when it starts.

GitHub Actions builds the setup on every push to `main`: open the latest run on the [Actions](https://github.com/maksym-sydorenko/BIRGA/actions) page and download `Birga-setup`. A tag such as `v1.2.3` also publishes a release with the setup of that version and the trained model.

### Use

1. **Open charts folder...** and choose a folder with CSV files.
2. **Update reports from SEC**. This is optional, but it makes signals noticeably more accurate. The first time takes several minutes for hundreds of stocks.
3. **Train model**. The app then scans all charts by itself.
4. Click a stock to see its chart. Signals are highlighted in the list.

**Every folder of charts has its own model**, so stocks and coins do not share one. It is saved after training to `%LOCALAPPDATA%\BIRGA\Models` and loaded when you open the folder again. The next training on the same folder replaces it. Use **Save model...** to keep a copy in another folder and **Load model...** to return to it.

To try the app without training, download `Birga-model-*.zip` from the [latest release](https://github.com/maksym-sydorenko/BIRGA/releases/latest) and unpack it. Open your own stock charts first, then choose the unpacked folder with **Load model...**. This model is for US stocks, not for crypto. Please read the [disclaimer](#disclaimer) first.

Use **Scan** after you update the CSV files, and update the report dates about once a quarter.

### Crypto

1. **Update crypto prices from Binance...** and choose an empty folder. The first download of more than 500 coins takes several minutes, later updates are faster.
2. **Train model**. Models for stocks do not suit coins.

Press the same button later to add new days. Prices are in USDT. Coins which are no longer traded are downloaded too: they are used for training, because without them the results would look better than they are, but they are not estimated. When trading of a coin was stopped and started again, the older part is kept in a separate chart, for example `LUNA-1`.

### What the model has learned

**Model description...** shows what the model pays attention to and how days with a signal differ from ordinary days. The text is saved next to the model as `birga-scanner.txt`. It is not one figure on the chart: the model combines many weak signs, and none of them alone makes a signal.

## Data format

Market data is not included. Put one stock in each file and name the file after it, for example `AAPL.csv`:

```csv
Date,Open,High,Low,Close,Volume
2015-01-02,27.847500,27.860001,26.837500,27.332500,212818400
2015-01-05,27.072500,27.162500,26.352501,26.562500,257142000
```

- One line per trading day, oldest first, dates as `yyyy-MM-dd`, decimal point `.`
- Prices should be adjusted for splits, otherwise a split looks like a huge move
- Leave out the current day until the market closes
- A stock needs at least 311 days of history to be estimated. Training needs several years and works better with hundreds of stocks

Files of 1 KB or less are ignored. Invalid lines are skipped and reported in the log.

Report dates are kept in the same folder, in `report-dates.txt`. They are available only for companies that report to SEC on form 8-K, so funds and most foreign companies have none. Stocks without them are still estimated, but less accurately.

## Reading the results

| Column | Meaning |
|---|---|
| Probability | Chance of an unusual move within the next 10 trading days |
| Vs usual | How many times higher this is than for an average day |
| Move | Size of a move that counts as unusual for this stock |
| Report | Expected date of the next report: the date of last year's report plus 52 weeks. It is an estimate, not an announced date |

On the chart, orange marks are signals in data the model has not seen. Gray marks are in the period used to build the model, so they look better than they really are. Blue diamonds are company reports.

The two lines above the chart show how this stock moved after its last 12 reports: how many times up and down, the typical size and the extremes, on the day of the reaction and over 10 trading days starting with it. This is history, not a forecast of the direction. Point at a day with a diamond to see the reaction to that report.

## How it works

**Target.** A move is unusual when, 10 trading days later, the close has changed at least 1.5 times more than is typical for this stock over the last year.

**Features.** 46 values. 41 are calculated from price and volume: volatility, trend, distance from highs and lows, volume bursts, and what happened in the same days one to four quarters ago. 5 describe past reports and the expected date of the next one.

**Model.** Gradient boosted trees (LightGBM through ML.NET).

**Testing.** Data is split by date: the first 70% for training, the next 15% for choosing the signal level, and the last 15% for testing.

## How good is it?

Results on 378 US stocks and the SPY fund, March 2025 to December 2026, on data not used to build the model, with report dates for 376 of them:

| Selected days | Unusual move happened | Up | Down |
|---|---|---|---|
| All days | 12.1% | 6.2% | 5.9% |
| Simple rule: recent volatility is higher than usual | 14.7% | 8.4% | 6.3% |
| Model signals without report dates | 19.0% | 10.8% | 8.2% |
| **Model signals** | **25.1%** | 14.9% | 10.1% |

Signals come true about 2 times more often than an average day, but **about 3 of 4 do not**. Keep in mind:

- The stocks were in the S&P 500 at the end of 2014, but data for about a quarter of that list was not available, including companies that were later acquired or went bankrupt.
- Trading costs are not considered, and the app was not tested as a trading strategy.

### Crypto

On 568 coins, August 2025 to December 2026:

| Selected days | Unusual move happened | Up | Down |
|---|---|---|---|
| All days | 9.6% | 3.2% | 6.3% |
| Simple rule: recent volatility is higher than usual | 13.2% | 3.8% | 9.3% |
| **Model signals** | **15.4%** | 5.8% | 9.5% |

This is weaker than for stocks: **more than 4 of 5 signals do not come true**, and in some years the model is hardly better than the simple rule.

## Project structure

| File | Purpose |
|---|---|
| `Birga/MainForm.cs` | Window, list of stocks and chart |
| `Birga/BinancePrices.cs` | Downloading crypto prices |
| `Birga/ChartData.cs` | Loading and checking CSV files |
| `Birga/ModelDescription.cs` | What the model has learned, in words |
| `Birga/FolderModels.cs` | Which model belongs to which folder |
| `Birga/ReportDates.cs` | Downloading and keeping report dates |
| `Birga/ReportHistory.cs` | Moves after past reports |
| `Birga/TrainingData.cs` | Features, target and split by date |
| `Birga/Model.cs` | Training, estimation, saving and loading |
| `Birga/VisibleRangeRule.cs` | Vertical scale of the chart |
| `Model/` | Trained model for releases. Replace it when the features or the file format change |
| `Setup/` | Installer, made with [WiX](https://wixtoolset.org/) |
| `.github/workflows/build.yml` | Build on GitHub |

Built with [ML.NET](https://github.com/dotnet/machinelearning) and [ScottPlot](https://scottplot.net/).

## Disclaimer

The app and the trained model are for research and education only. They are not financial advice.

They are provided "as is", without warranty of any kind. You use them at your own risk. The authors are not liable for any losses or other damage resulting from the use of the app, the model or their results.

## License

[MIT](LICENSE)
