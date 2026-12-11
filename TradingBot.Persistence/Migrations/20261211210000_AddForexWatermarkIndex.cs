using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace TradingBot.Persistence.Migrations;

[DbContext(typeof(TradingBotDbContext))]
[Migration("20261211210000_AddForexWatermarkIndex")]
public sealed class AddForexWatermarkIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.CreateIndex(
        "IX_ResearchCandidate_FxWatermark", "ResearchCandidateRecords",
        ["ReplayRunId", "InstrumentId", "StrategyId", "Timeframe", "PatternVersion", "FeatureVersion", "SourceEventId"]);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropIndex("IX_ResearchCandidate_FxWatermark", "ResearchCandidateRecords");
}
