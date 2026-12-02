using TradingBot.Application.DTOs;
namespace TradingBot.Application.Interfaces;

public interface IForexFeedConsistencyDiagnostics
{
    IReadOnlyList<ForexFeedConsistencySnapshot> GetFeedConsistency();
}
