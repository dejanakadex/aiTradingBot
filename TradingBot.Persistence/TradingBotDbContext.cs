using System;
using Microsoft.EntityFrameworkCore;
using TradingBot.Domain.Enums;

namespace TradingBot.Persistence
{
    public class TradingBotDbContext : DbContext
    {
        public TradingBotDbContext(DbContextOptions<TradingBotDbContext> options) : base(options)
        {
        }

        public DbSet<Candle> Candles { get; set; }
        public DbSet<MarketSnapshot> MarketSnapshots { get; set; }
        public DbSet<PatternDetection> PatternDetections { get; set; }
        public DbSet<AiAnalysisRecord> AiAnalysisRecords { get; set; }
        public DbSet<AiApiUsageRecord> AiApiUsageRecords { get; set; }
        public DbSet<StrategyDecisionRecord> StrategyDecisionRecords { get; set; }
        public DbSet<RiskDecisionRecord> RiskDecisionRecords { get; set; }
        public DbSet<ForexExecutionProofRecord> ForexExecutionProofRecords { get; set; }
        public DbSet<Trade> Trades { get; set; }
        public DbSet<OrderRecord> OrderRecords { get; set; }
        public DbSet<ExecutionRecord> ExecutionRecords { get; set; }
        public DbSet<BotSession> BotSessions { get; set; }
        public DbSet<PostTradeAnalysisRecord> PostTradeAnalysisRecords { get; set; }
        public DbSet<ExitManagementRecord> ExitManagementRecords { get; set; }
        public DbSet<ExitStopAuditRecord> ExitStopAuditRecords { get; set; }
        public DbSet<InstrumentRegistryRecord> InstrumentRegistryRecords { get; set; }
        public DbSet<InstrumentStatusTransitionRecord> InstrumentStatusTransitionRecords { get; set; }
        public DbSet<MarketDataStreamStateRecord> MarketDataStreamStateRecords { get; set; }
        public DbSet<MarketDataQualityIncidentRecord> MarketDataQualityIncidentRecords { get; set; }
        public DbSet<TickCoverageGapRecord> TickCoverageGapRecords { get; set; }
        public DbSet<HistoricalBackfillJobRecord> HistoricalBackfillJobRecords { get; set; }
        public DbSet<HistoricalBackfillSegmentRecord> HistoricalBackfillSegmentRecords { get; set; }
        public DbSet<HistoricalDataGapRecord> HistoricalDataGapRecords { get; set; }
        public DbSet<ReplayRunRecord> ReplayRunRecords { get; set; }
        public DbSet<ReplaySignalRecord> ReplaySignalRecords { get; set; }
        public DbSet<ReplayBacktestRecord> ReplayBacktestRecords { get; set; }
        public DbSet<ResearchCandidateRecord> ResearchCandidateRecords { get; set; }
        public DbSet<CandidateLabelRecord> CandidateLabelRecords { get; set; }
        public DbSet<ResearchEvaluationRunRecord> ResearchEvaluationRunRecords { get; set; }
        public DbSet<ResearchCalibrationProfileRecord> ResearchCalibrationProfileRecords { get; set; }
        public DbSet<ResearchCalibrationApprovalRecord> ResearchCalibrationApprovalRecords { get; set; }
        public DbSet<PortfolioRiskReservationRecord> PortfolioRiskReservationRecords { get; set; }
        public DbSet<PortfolioRiskReservationAuditRecord> PortfolioRiskReservationAuditRecords { get; set; }
        public DbSet<SignalArbitrationRecord> SignalArbitrationRecords { get; set; }
        public DbSet<SignalArbitrationAuditRecord> SignalArbitrationAuditRecords { get; set; }
        public DbSet<VirtualAllocationOrderRecord> VirtualAllocationOrderRecords { get; set; }
        public DbSet<TradingControlStateRecord> TradingControlStateRecords { get; set; }
        public DbSet<ScalpingExecutionDecisionRecord> ScalpingExecutionDecisionRecords { get; set; }
        public DbSet<InstrumentRolloutEvaluationRecord> InstrumentRolloutEvaluationRecords { get; set; }
        public DbSet<NumericalModelRecord> NumericalModelRecords { get; set; }
        public DbSet<NumericalModelDecisionRecord> NumericalModelDecisionRecords { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<TickCoverageGapRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.InstrumentId, x.StartUtc });
                b.HasIndex(x => x.RecordedAtUtc);
            });

            modelBuilder.Entity<Candle>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.Symbol, x.Timeframe, x.TimestampUtc }).IsUnique();
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.ReceivedTimeUtc);
                b.HasIndex(x => x.QualityStatus);
            });

            modelBuilder.Entity<Trade>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.OpenedUtc);
                b.HasIndex(x => x.ClosedUtc);
                b.HasIndex(x => x.Symbol);
            });

            modelBuilder.Entity<PostTradeAnalysisRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.SourceTradeId).IsUnique(false);
                b.HasIndex(x => x.ExitManagementId).IsUnique();
                b.HasIndex(x => x.SourceTradeId, "IX_PostTradeAnalysisRecords_AutomaticSourceTrade").IsUnique()
                    .HasFilter("\"ExitManagementId\" IS NOT NULL");
                b.HasIndex(x => x.Symbol);
                b.HasIndex(x => x.Pattern);
                b.HasIndex(x => x.ClosedUtc);
                b.HasIndex(x => x.MarketRegime);
                b.HasIndex(x => x.AboveVwap);
                b.HasIndex(x => x.FifteenMinuteTrend);
                b.HasIndex(x => x.AiDecision);
            });

            modelBuilder.Entity<ExitManagementRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.Symbol);
                b.HasIndex(x => x.EntryBrokerOrderId).IsUnique();
                b.HasIndex(x => x.ProtectiveStopBrokerOrderId);
                b.HasIndex(x => x.TakeProfitBrokerOrderId);
                b.HasIndex(x => x.ExitBrokerOrderId);
                b.HasIndex(x => x.State);
                b.HasIndex(x => x.UpdatedUtc);
                b.HasIndex(x => x.SignalId);
                b.HasIndex(x => x.ExitDeadlineUtc);
            });

            modelBuilder.Entity<ExitStopAuditRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.TradeId);
                b.HasIndex(x => x.Symbol);
                b.HasIndex(x => x.EntryBrokerOrderId);
                b.HasIndex(x => x.BrokerOrderId);
                b.HasIndex(x => x.TimestampUtc);
            });

            modelBuilder.Entity<OrderRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.BrokerOrderId).IsUnique().HasFilter("BrokerOrderId <> ''");
                b.HasIndex(x => x.ClientOrderKey).IsUnique().HasFilter("ClientOrderKey <> ''");
                b.HasIndex(x => x.IntentId).IsUnique().HasFilter("IntentId <> '00000000-0000-0000-0000-000000000000'");
                b.HasIndex(x => x.Status);
                b.HasIndex(x => x.UpdatedUtc);
            });

            modelBuilder.Entity<PatternDetection>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.PatternKey).IsUnique().HasFilter("PatternKey <> ''");
                b.HasIndex(x => x.SignalId);
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => new { x.InstrumentId, x.StrategyId, x.Timeframe, x.Direction, x.DetectedAtUtc });
                b.HasIndex(x => x.PatternType);
                b.HasIndex(x => x.Symbol);
                b.Property(x => x.InstrumentId).UseCollation("NOCASE");
            });

            modelBuilder.Entity<AiAnalysisRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.TimestampUtc);
                b.HasIndex(x => x.AgentType);
                b.HasIndex(x => x.Model);
                b.HasIndex(x => x.PromptVersion);
            });

            modelBuilder.Entity<AiApiUsageRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.TimestampUtc);
                b.HasIndex(x => x.AgentType);
                b.HasIndex(x => x.RequestType);
                b.HasIndex(x => x.Symbol);
                b.HasIndex(x => x.Pattern);
                b.HasIndex(x => x.Success);
                b.HasIndex(x => x.Model);
                b.HasIndex(x => x.PromptVersion);
            });

            // Basic indexes for other entities
            modelBuilder.Entity<ExecutionRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.BrokerExecutionId).IsUnique();
                b.HasIndex(x => x.OrderRecordId);
            });

            modelBuilder.Entity<TradingControlStateRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Version).IsConcurrencyToken();
            });

            modelBuilder.Entity<ScalpingExecutionDecisionRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.SignalId);
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.Symbol);
                b.HasIndex(x => x.EvaluatedAtUtc);
                b.HasIndex(x => x.Approved);
            });

            modelBuilder.Entity<InstrumentRolloutEvaluationRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.EvaluatedAtUtc);
                b.HasIndex(x => x.StatusAfter);
                b.HasIndex(x => x.Suspended);
            });

            modelBuilder.Entity<NumericalModelRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.EvaluationRunId).IsUnique();
                b.HasIndex(x => new { x.InstrumentId, x.StrategyId, x.ModelVersion }).IsUnique();
                b.HasIndex(x => x.Status);
                b.HasIndex(x => x.CreatedAtUtc);
            });

            modelBuilder.Entity<NumericalModelDecisionRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.ModelId, x.DecidedAtUtc });
                b.HasIndex(x => new { x.InstrumentId, x.StrategyId, x.DecidedAtUtc });
            });

            modelBuilder.Entity<InstrumentRegistryRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.InstrumentId).IsUnique();
                b.HasIndex(x => x.Symbol);
                b.HasIndex(x => x.Status);
                b.HasIndex(x => x.ConfiguredEnabled);
                b.HasIndex(x => x.UpdatedAtUtc);
                b.Property(x => x.InstrumentId).UseCollation("NOCASE");
                b.Property(x => x.Version).IsConcurrencyToken();
            });

            modelBuilder.Entity<InstrumentStatusTransitionRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.ToStatus);
                b.HasIndex(x => x.TimestampUtc);
            });

            modelBuilder.Entity<MarketDataStreamStateRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.StreamKey).IsUnique();
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.Status);
                b.HasIndex(x => x.UpdatedAtUtc);
                b.Property(x => x.StreamKey).UseCollation("NOCASE");
                b.Property(x => x.Version).IsConcurrencyToken();
            });

            modelBuilder.Entity<MarketDataQualityIncidentRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.EventId);
                b.HasIndex(x => x.StreamKey);
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.Status);
                b.HasIndex(x => x.RecordedAtUtc);
            });

            modelBuilder.Entity<HistoricalBackfillJobRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.InstrumentId, x.Timeframe }).IsUnique();
                b.HasIndex(x => x.Status);
                b.HasIndex(x => x.NextAttemptUtc);
                b.HasIndex(x => x.UpdatedAtUtc);
                b.Property(x => x.InstrumentId).UseCollation("NOCASE");
                b.Property(x => x.Timeframe).UseCollation("NOCASE");
                b.Property(x => x.Version).IsConcurrencyToken();
            });

            modelBuilder.Entity<HistoricalBackfillSegmentRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.JobId, x.StartUtc, x.EndUtc }).IsUnique();
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.Status);
                b.HasIndex(x => x.RequestedAtUtc);
            });

            modelBuilder.Entity<HistoricalDataGapRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.JobId, x.StartUtc, x.EndUtc }).IsUnique();
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.DetectedAtUtc);
            });

            modelBuilder.Entity<ReplayRunRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.Status);
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.CreatedAtUtc);
                b.HasIndex(x => x.UpdatedAtUtc);
                b.Property(x => x.InstrumentId).UseCollation("NOCASE");
                b.Property(x => x.Version).IsConcurrencyToken();
            });

            modelBuilder.Entity<ReplaySignalRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.ReplayRunId, x.SignalId }).IsUnique();
                b.HasIndex(x => new { x.ReplayRunId, x.DetectedAtUtc });
                b.HasIndex(x => x.SourceEventId);
            });

            modelBuilder.Entity<ReplayBacktestRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.ReplayRunId, x.RequestSha256 }).IsUnique();
            });

            modelBuilder.Entity<ResearchCandidateRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.RecordKey).IsUnique();
                b.HasIndex(x => x.CandidateKey);
                b.HasIndex(x => x.ReplayRunId);
                b.HasIndex(x => x.InstrumentId);
                b.HasIndex(x => x.Outcome);
                b.HasIndex(x => new { x.InstrumentId, x.StrategyId, x.Timeframe, x.Direction, x.EvaluatedAtUtc });
                b.HasIndex(x => new { x.ReplayRunId, x.InstrumentId, x.StrategyId, x.Timeframe, x.DecisionStage, x.Outcome, x.EvaluatedAtUtc })
                    .HasDatabaseName("IX_ResearchCandidate_FxCooldown");
                b.HasIndex(x => new { x.ReplayRunId, x.InstrumentId, x.StrategyId, x.Timeframe, x.PatternVersion, x.FeatureVersion, x.SourceEventId })
                    .HasDatabaseName("IX_ResearchCandidate_FxWatermark");
                b.Property(x => x.InstrumentId).UseCollation("NOCASE");
                b.HasMany(x => x.Labels)
                    .WithOne(x => x.ResearchCandidate)
                    .HasForeignKey(x => x.ResearchCandidateId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<CandidateLabelRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.ResearchCandidateId, x.HorizonSeconds }).IsUnique();
                b.HasIndex(x => new { x.Status, x.WindowEndUtc });
            });

            modelBuilder.Entity<ResearchEvaluationRunRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.RunKey).IsUnique();
                b.HasIndex(x => x.ReplayRunId);
                b.HasIndex(x => new { x.InstrumentId, x.StrategyId, x.HorizonSeconds, x.CompletedAtUtc });
                b.HasIndex(x => x.EvaluationVersion);
                b.Property(x => x.InstrumentId).UseCollation("NOCASE");
            });

            modelBuilder.Entity<ResearchCalibrationProfileRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.ProfileKey).IsUnique();
                b.HasIndex(x => x.EvaluationRunId);
                b.HasIndex(x => x.Status);
                b.HasIndex(x => new { x.InstrumentId, x.StrategyId, x.HorizonSeconds, x.ModelVersion }).IsUnique();
                b.HasIndex(x => new { x.InstrumentId, x.StrategyId, x.HorizonSeconds })
                    .IsUnique()
                    .HasFilter("\"Status\" = 1");
                b.HasIndex(x => x.CalibrationVersion);
                b.Property(x => x.InstrumentId).UseCollation("NOCASE");
                b.Property(x => x.Revision).IsConcurrencyToken();
                b.HasMany(x => x.ApprovalHistory)
                    .WithOne(x => x.CalibrationProfile)
                    .HasForeignKey(x => x.CalibrationProfileId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ResearchCalibrationApprovalRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => new { x.CalibrationProfileId, x.Revision }).IsUnique();
                b.HasIndex(x => x.CreatedAtUtc);
                b.HasIndex(x => x.Action);
            });

            modelBuilder.Entity<PortfolioRiskReservationRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.ReservationKey).IsUnique();
                b.HasIndex(x => x.AccountId);
                b.HasIndex(x => x.SignalId);
                b.HasIndex(x => new { x.Status, x.ExpiresAtUtc });
                b.HasIndex(x => new { x.InstrumentId, x.Status });
                b.HasIndex(x => new { x.StrategyId, x.Status });
                b.Property(x => x.InstrumentId).UseCollation("NOCASE");
                b.Property(x => x.Symbol).UseCollation("NOCASE");
                b.Property(x => x.Version).IsConcurrencyToken();
            });

            modelBuilder.Entity<ForexExecutionProofRecord>(b =>
            {
                b.HasKey(x => x.ReservationId);
                b.HasIndex(x => x.InstrumentId);
            });

            modelBuilder.Entity<PortfolioRiskReservationAuditRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.ReservationId);
                b.HasIndex(x => x.TimestampUtc);
            });

            modelBuilder.Entity<SignalArbitrationRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.ArbitrationKey).IsUnique();
                b.HasIndex(x => x.SignalId).IsUnique();
                b.HasIndex(x => x.AccountId);
                b.HasIndex(x => new { x.InstrumentId, x.Status });
                b.HasIndex(x => new { x.StrategyId, x.Status });
                b.HasIndex(x => new { x.Status, x.ExpiresAtUtc });
                b.Property(x => x.InstrumentId).UseCollation("NOCASE");
                b.Property(x => x.Symbol).UseCollation("NOCASE");
                b.Property(x => x.Version).IsConcurrencyToken();
            });

            modelBuilder.Entity<SignalArbitrationAuditRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.ArbitrationId);
                b.HasIndex(x => x.TimestampUtc);
            });

            modelBuilder.Entity<VirtualAllocationOrderRecord>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.BrokerOrderId).IsUnique();
                b.HasIndex(x => new { x.ArbitrationId, x.IsEntry });
            });
        }
    }
}
