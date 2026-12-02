# Direct EUR/USD feed diagnostic

This separate process captures the official pinned SDK's raw protobuf BidAsk fields,
decoded tick-by-tick callbacks and L1 bid/ask callbacks for the same EUR/CASH/USD/IDEALPRO
contract. It bypasses the bot adapter, SQLite and Parquet. It makes no order or account
requests and does not change TWS settings or the running collector.

```powershell
dotnet run --project scripts/FxFeedProbe/FxFeedProbe.csproj -c Release -- C:\absolute\new-report.json
```

Uses local paper TWS port **7497**, separate client **98**, and a 30-second sample.
Use only with paper TWS; the port alone cannot authenticate an account's paper status.
Client 98 must be unused. Output must be a new absolute file in an existing directory.
The handshake has a 15-second timeout; subscriptions are cancelled and the connection
is closed after the observation. No reconnect loop or automatic recovery is attempted.

The report keeps up to 600 callback records and 100 numeric error codes; counters
include all received callbacks. No account IDs, error message text or order IDs are
saved. The protobuf and decoded values may be compared in callback order within the
retained sample; L1 is asynchronous and is not expected to match every individual tick.
Non-finite diagnostic values are preserved as named JSON strings, not corrected prices.
No prices are corrected, no threshold is adjusted, and no dataset/model is approved.

Run this **while anomalous quotes are present**, before restarting TWS, to preserve
evidence. Compare the same contract with TWS Time & Sales and the collector. A normal
sample after recovery cannot explain an earlier outage. Raw protobuf agreement with
decoded callbacks helps separate decoder behavior from upstream content; it is not
an independent market-price source. Preserve the report and the TWS/API versions
for any subsequent broker support investigation.
