using IBApi;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
// Diagnostic only: a separate client, no account queries, database, bot adapter or order calls.
if (args.Length != 1 || !Path.IsPathFullyQualified(args[0]))
    throw new ArgumentException("Supply one new absolute JSON output path. Uses paper port 7497, client 98, 30 seconds.");
var output = Path.GetFullPath(args[0]); if (File.Exists(output) || Directory.Exists(output)) throw new IOException("New output required");
var wrapper = new Capture(); var signal = new EReaderMonitorSignal(); var client = new EClientSocket(wrapper, signal);
var started = DateTime.UtcNow; client.eConnect("127.0.0.1", 7497, 98);
var reader = new EReader(client, signal); reader.Start();
using var stop = new CancellationTokenSource();
var pump = Task.Run(() => { while (!stop.IsCancellationRequested && client.IsConnected()) { signal.waitForSignal(); reader.processMsgs(); } });
try
{
    await wrapper.Ready.Task.WaitAsync(TimeSpan.FromSeconds(15));
    var contract = new Contract { Symbol = "EUR", SecType = "CASH", Currency = "USD", Exchange = "IDEALPRO" };
    client.reqMktData(8101, contract, "", false, false, []);
    client.reqTickByTickData(8102, contract, "BidAsk", 0, false);
    await Task.Delay(TimeSpan.FromSeconds(30));
    client.cancelMktData(8101); client.cancelTickByTickData(8102);
    await using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    await JsonSerializer.SerializeAsync(file, new { started, finished = DateTime.UtcNow, serverVersion = client.ServerVersion, sdk = typeof(EClientSocket).Assembly.GetName().Version?.ToString(), canSendOrders = false, scope = "Independent direct official SDK diagnostic. No bot adapter, database or order requests. Bounded samples; no price correction.", wrapper.TotalTicks, wrapper.TotalProto, wrapper.TotalL1, records = wrapper.Rows.ToArray(), errorCodes = wrapper.Errors.ToArray() }, new JsonSerializerOptions { WriteIndented = true, NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals });
}
finally { stop.Cancel(); client.eDisconnect(); signal.issueSignal(); await pump.WaitAsync(TimeSpan.FromSeconds(5)); }
Console.WriteLine($"Captured ticks={wrapper.TotalTicks}, protobuf={wrapper.TotalProto}, L1={wrapper.TotalL1}; no orders.");
sealed class Capture : DefaultEWrapper
{
    public TaskCompletionSource<bool> Ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public ConcurrentQueue<object> Rows = new(); public ConcurrentQueue<int> Errors = new(); public int TotalTicks, TotalProto, TotalL1;
    public override void nextValidId(int id) => Ready.TrySetResult(true);
    public override void error(int id, long at, int code, string message, string advanced) { if (Errors.Count < 100) Errors.Enqueue(code); }
    public override void tickPrice(int id, int field, double price, TickAttrib attr) { if (field is not (1 or 2)) return; Interlocked.Increment(ref TotalL1); if (Rows.Count < 600) Rows.Enqueue(new { kind = "L1", at = DateTime.UtcNow, field, price }); }
    public override void tickByTickBidAsk(int id, long time, double bid, double ask, decimal bidSize, decimal askSize, TickAttribBidAsk attr) { Interlocked.Increment(ref TotalTicks); if (Rows.Count < 600) Rows.Enqueue(new { kind = "BidAsk", at = DateTime.UtcNow, time, bid, ask, bidSize, askSize, attr.BidPastLow, attr.AskPastHigh }); }
    public override void tickByTickDataProtoBuf(IBApi.protobuf.TickByTickData data) { Interlocked.Increment(ref TotalProto); var q = data.HistoricalTickBidAsk; if (q != null && Rows.Count < 600) Rows.Enqueue(new { kind = "protobuf", at = DateTime.UtcNow, q.HasPriceBid, q.PriceBid, q.HasPriceAsk, q.PriceAsk }); }
}
