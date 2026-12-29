BIRGA trained model

HOW TO USE
1. Unpack all files to any folder.
2. In BIRGA press "Open charts folder..." and choose a folder with your CSV charts.
   Charts are not included. The format is described at
   https://github.com/maksym-sydorenko/BIRGA#data-format
3. Press "Load model..." and choose the folder with this model.
4. Press "Update reports from SEC". Without the dates signals are less accurate.

WHAT IT IS
A model for US stocks, it does not suit crypto. What it has learned is in birga-scanner.txt.
The model estimates how likely a stock is to make an unusually large move within
the next 10 trading days. It does not predict whether the price will go up or down.

Built on daily data of 378 US stocks and the SPY fund before 2025-03-11.
On later data, until December 2026, 25.1% of its signals came true, compared with
12.1% for an average day. So about 3 of 4 signals do not come true.
Results in the future may be worse.

DISCLAIMER
The model is for research and education only. It is not financial advice.
It is provided "as is", without warranty of any kind. You use it at your own risk.
The authors are not liable for any losses or other damage resulting from the use of
the model, the app or their results.
