using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Models;
using System.Text.Json;

namespace ApprovalService.Infrastructure.Context;

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext context, ILogger logger)
    {
        try
        {
            var canConnect = await context.Database.CanConnectAsync();
            if (!canConnect)
            {
                logger.LogError("Cannot connect to database — seeding skipped");
                return;
            }

            var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
            if (pendingMigrations.Any())
            {
                logger.LogWarning("Database has {Count} pending migrations — seeding skipped", pendingMigrations.Count());
                return;
            }

            logger.LogInformation("Database validated — connection OK, no pending migrations");

            if (await context.ApprovalPolicies.AnyAsync())
            {
                logger.LogInformation("Seed data already exists — skipping");
                return;
            }

            logger.LogInformation("Seeding development data...");

            var now = DateTime.UtcNow;
            var adminUser = "a1b2c3d4-0000-0000-0000-000000000001";

            var policies = SeedPolicies(now, adminUser);
            await context.ApprovalPolicies.AddRangeAsync(policies);

            var routingRules = SeedRoutingRules(now, policies);
            await context.ApprovalRoutingRules.AddRangeAsync(routingRules);

            var requests = SeedRequests(now, policies);
            await context.ApprovalRequests.AddRangeAsync(requests);

            var decisions = SeedDecisions(now, requests);
            await context.ApprovalDecisions.AddRangeAsync(decisions);

            var auditLogs = SeedAuditLogs(now, requests);
            await context.ApprovalAuditLogs.AddRangeAsync(auditLogs);

            var policyAuditLogs = SeedPolicyAuditLogs(now, adminUser, policies);
            await context.PolicyAuditLogs.AddRangeAsync(policyAuditLogs);

            await context.SaveChangesAsync();

            logger.LogInformation(
                "Seed complete: {Policies} policies, {Rules} rules, {Requests} requests, {Decisions} decisions, {AuditLogs} audit logs, {PolicyLogs} policy logs",
                policies.Count, routingRules.Count, requests.Count, decisions.Count, auditLogs.Count, policyAuditLogs.Count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database validation failed during seed initialization");
            throw;
        }
    }

    // ── Stable GUIDs ──

    private static class Ids
    {
        // Policies
        public static readonly Guid BulkPayoutPolicy = Guid.Parse("10000000-0000-0000-0000-000000000001");
        public static readonly Guid WalletAdjPolicy = Guid.Parse("10000000-0000-0000-0000-000000000002");
        public static readonly Guid ManualReversalPolicy = Guid.Parse("10000000-0000-0000-0000-000000000003");
        public static readonly Guid FloatAdjPolicy = Guid.Parse("10000000-0000-0000-0000-000000000004");
        public static readonly Guid SettlementPolicy = Guid.Parse("10000000-0000-0000-0000-000000000005");

        // Requests
        public static readonly Guid Req1 = Guid.Parse("20000000-0000-0000-0000-000000000001");
        public static readonly Guid Req2 = Guid.Parse("20000000-0000-0000-0000-000000000002");
        public static readonly Guid Req3 = Guid.Parse("20000000-0000-0000-0000-000000000003");
        public static readonly Guid Req4 = Guid.Parse("20000000-0000-0000-0000-000000000004");
        public static readonly Guid Req5 = Guid.Parse("20000000-0000-0000-0000-000000000005");
        public static readonly Guid Req6 = Guid.Parse("20000000-0000-0000-0000-000000000006");
        public static readonly Guid Req7 = Guid.Parse("20000000-0000-0000-0000-000000000007");
        public static readonly Guid Req8 = Guid.Parse("20000000-0000-0000-0000-000000000008");

        // Users
        public const string FinanceManager1 = "a1b2c3d4-0000-0000-0000-000000000010";
        public const string FinanceManager2 = "a1b2c3d4-0000-0000-0000-000000000011";
        public const string FinanceDirector = "a1b2c3d4-0000-0000-0000-000000000020";
        public const string TreasuryOfficer = "a1b2c3d4-0000-0000-0000-000000000030";
        public const string OpsManager = "a1b2c3d4-0000-0000-0000-000000000040";
        public const string OpsLead = "a1b2c3d4-0000-0000-0000-000000000041";
        public const string Maker1 = "a1b2c3d4-0000-0000-0000-000000000100";
        public const string Maker2 = "a1b2c3d4-0000-0000-0000-000000000101";
        public const string Maker3 = "a1b2c3d4-0000-0000-0000-000000000102";
    }

    // ── Policies ──

    private static List<ApprovalPolicy> SeedPolicies(DateTime now, string adminUser)
    {
        var admin = Guid.Parse(adminUser);
        return
        [
            new()
            {
                Id = Ids.BulkPayoutPolicy, EntityType = ApprovalEntityType.BulkPayout,
                Mode = ApprovalMode.Hierarchy, RequiredApprovals = 2, MaxLevel = 2,
                EscalationThresholdHours = 24, IsActive = true,
                CreatedOn = now.AddDays(-30), CreatedBy = admin
            },
            new()
            {
                Id = Ids.WalletAdjPolicy, EntityType = ApprovalEntityType.WalletAdjustment,
                Mode = ApprovalMode.Single, RequiredApprovals = 1, MaxLevel = 1,
                IsActive = true, CreatedOn = now.AddDays(-28), CreatedBy = admin
            },
            new()
            {
                Id = Ids.ManualReversalPolicy, EntityType = ApprovalEntityType.ManualReversal,
                Mode = ApprovalMode.Multi, RequiredApprovals = 2, MaxLevel = 1,
                IsActive = true, CreatedOn = now.AddDays(-25), CreatedBy = admin
            },
            new()
            {
                Id = Ids.FloatAdjPolicy, EntityType = ApprovalEntityType.FloatAdjustment,
                Mode = ApprovalMode.Single, RequiredApprovals = 1, MaxLevel = 1,
                IsActive = true, CreatedOn = now.AddDays(-20), CreatedBy = admin
            },
            new()
            {
                Id = Ids.SettlementPolicy, EntityType = ApprovalEntityType.SettlementOverride,
                Mode = ApprovalMode.Hierarchy, RequiredApprovals = 3, MaxLevel = 3,
                EscalationThresholdHours = 12, IsActive = true,
                CreatedOn = now.AddDays(-15), CreatedBy = admin
            }
        ];
    }

    // ── Routing Rules ──

    private static List<ApprovalRoutingRule> SeedRoutingRules(DateTime now, List<ApprovalPolicy> policies)
    {
        var bp = Ids.BulkPayoutPolicy;
        var wa = Ids.WalletAdjPolicy;
        var mr = Ids.ManualReversalPolicy;
        var fa = Ids.FloatAdjPolicy;
        var so = Ids.SettlementPolicy;

        return
        [
            // BulkPayout: L1=finance-manager, L2=finance-director
            Rule(bp, 1, "finance-manager", now.AddDays(-30)),
            Rule(bp, 2, "finance-director", now.AddDays(-30)),

            // WalletAdjustment: L1=ops-manager or ops-lead
            Rule(wa, 1, "ops-manager", now.AddDays(-28)),
            Rule(wa, 1, "ops-lead", now.AddDays(-28)),

            // ManualReversal: L1=finance-manager or treasury-officer (needs 2)
            Rule(mr, 1, "finance-manager", now.AddDays(-25)),
            Rule(mr, 1, "treasury-officer", now.AddDays(-25)),

            // FloatAdjustment: L1=treasury-officer
            Rule(fa, 1, "treasury-officer", now.AddDays(-20)),

            // SettlementOverride: L1=ops-lead, L2=finance-manager, L3=compliance-officer
            Rule(so, 1, "ops-lead", now.AddDays(-15)),
            Rule(so, 2, "finance-manager", now.AddDays(-15)),
            Rule(so, 3, "compliance-officer", now.AddDays(-15))
        ];
    }

    private static ApprovalRoutingRule Rule(Guid policyId, int level, string role, DateTime createdOn) => new()
    {
        Id = Guid.NewGuid(), ApprovalPolicyId = policyId,
        ApprovalLevel = level, AllowedRole = role,
        CreatedOn = createdOn, IsActive = true
    };

    // ── Requests ──

    private static List<ApprovalRequest> SeedRequests(DateTime now, List<ApprovalPolicy> policies)
    {
        return
        [
            // Pending — BulkPayout hierarchy, awaiting L1
            Request(Ids.Req1, ApprovalEntityType.BulkPayout, "BP-2026-0451",
                Ids.Maker1, "finance-analyst", ApprovalStatus.Pending, ApprovalMode.Hierarchy,
                requiredApprovals: 2, currentLevel: 0, amount: 125_000m, currency: "USD",
                correlationId: "corr-bp-0451", policyId: Ids.BulkPayoutPolicy,
                metadata: new { batchId = "BATCH-2026-0451", recipientCount = "342", paymentMethod = "ACH" },
                createdOn: now.AddHours(-6)),

            // Pending — WalletAdjustment single
            Request(Ids.Req2, ApprovalEntityType.WalletAdjustment, "WA-2026-1102",
                Ids.Maker2, "support-agent", ApprovalStatus.Pending, ApprovalMode.Single,
                requiredApprovals: 1, currentLevel: 0, amount: 500m, currency: "EUR",
                correlationId: "corr-wa-1102", policyId: Ids.WalletAdjPolicy,
                metadata: new { walletId = "W-9923-EU", reason = "Customer goodwill credit", ticketId = "SUP-44821" },
                createdOn: now.AddHours(-3)),

            // PartiallyApproved — ManualReversal multi (1 of 2 done)
            Request(Ids.Req3, ApprovalEntityType.ManualReversal, "MR-2026-0033",
                Ids.Maker1, "finance-analyst", ApprovalStatus.PartiallyApproved, ApprovalMode.Multi,
                requiredApprovals: 2, currentLevel: 0, amount: 8_200.50m, currency: "USD",
                correlationId: "corr-mr-0033", policyId: Ids.ManualReversalPolicy,
                metadata: new { originalTxnId = "TXN-2026-887431", reversalReason = "Duplicate settlement" },
                createdOn: now.AddDays(-1)),

            // PartiallyApproved — SettlementOverride hierarchy (L1 done, awaiting L2)
            Request(Ids.Req4, ApprovalEntityType.SettlementOverride, "SO-2026-0012",
                Ids.Maker2, "settlement-analyst", ApprovalStatus.PartiallyApproved, ApprovalMode.Hierarchy,
                requiredApprovals: 3, currentLevel: 1, amount: 430_000m, currency: "USD",
                correlationId: "corr-so-0012", policyId: Ids.SettlementPolicy,
                metadata: new { settlementId = "STL-2026-03-06-001", overrideReason = "FX rate correction" },
                createdOn: now.AddDays(-2)),

            // Approved — BulkPayout hierarchy (L1+L2 complete)
            Request(Ids.Req5, ApprovalEntityType.BulkPayout, "BP-2026-0398",
                Ids.Maker3, "finance-analyst", ApprovalStatus.Approved, ApprovalMode.Hierarchy,
                requiredApprovals: 2, currentLevel: 2, amount: 67_000m, currency: "USD",
                correlationId: "corr-bp-0398", policyId: Ids.BulkPayoutPolicy,
                metadata: new { batchId = "BATCH-2026-0398", recipientCount = "128", paymentMethod = "Wire" },
                createdOn: now.AddDays(-4), completedAt: now.AddDays(-3).AddHours(4)),

            // Approved — WalletAdjustment single
            Request(Ids.Req6, ApprovalEntityType.WalletAdjustment, "WA-2026-1055",
                Ids.Maker1, "support-agent", ApprovalStatus.Approved, ApprovalMode.Single,
                requiredApprovals: 1, currentLevel: 0, amount: 150m, currency: "EUR",
                correlationId: "corr-wa-1055", policyId: Ids.WalletAdjPolicy,
                metadata: new { walletId = "W-8811-EU", reason = "Refund for failed top-up", ticketId = "SUP-44102" },
                createdOn: now.AddDays(-5), completedAt: now.AddDays(-5).AddHours(2)),

            // Rejected — ManualReversal
            Request(Ids.Req7, ApprovalEntityType.ManualReversal, "MR-2026-0028",
                Ids.Maker2, "finance-analyst", ApprovalStatus.Rejected, ApprovalMode.Multi,
                requiredApprovals: 2, currentLevel: 0, amount: 15_400m, currency: "USD",
                correlationId: "corr-mr-0028", policyId: Ids.ManualReversalPolicy,
                metadata: new { originalTxnId = "TXN-2026-776210", reversalReason = "Customer dispute" },
                createdOn: now.AddDays(-7), completedAt: now.AddDays(-6).AddHours(3)),

            // Expired — BulkPayout
            Request(Ids.Req8, ApprovalEntityType.BulkPayout, "BP-2026-0310",
                Ids.Maker3, "finance-analyst", ApprovalStatus.Expired, ApprovalMode.Hierarchy,
                requiredApprovals: 2, currentLevel: 0, amount: 220_000m, currency: "USD",
                correlationId: "corr-bp-0310", policyId: Ids.BulkPayoutPolicy,
                metadata: new { batchId = "BATCH-2026-0310", recipientCount = "567", paymentMethod = "ACH" },
                createdOn: now.AddDays(-10), completedAt: now.AddDays(-8))
        ];
    }

    private static ApprovalRequest Request(
        Guid id, ApprovalEntityType entityType, string entityId,
        string requestedBy, string role, ApprovalStatus status, ApprovalMode mode,
        int requiredApprovals, int currentLevel, decimal amount, string currency,
        string correlationId, Guid policyId, object metadata,
        DateTime createdOn, DateTime? completedAt = null) => new()
    {
        Id = id, EntityType = entityType, EntityId = entityId,
        RequestedByUserId = requestedBy, RequestedByRole = role,
        RequestedByIpAddress = "10.0.1.50", RequestedBySessionId = $"sess-{id.ToString()[..8]}",
        Status = status, Mode = mode, RequiredApprovals = requiredApprovals,
        CurrentLevel = currentLevel, Amount = amount, Currency = currency,
        CorrelationId = correlationId, PolicyVersion = policyId.ToString(),
        Metadata = JsonSerializer.Serialize(metadata),
        CreatedOn = createdOn, CompletedAt = completedAt, IsActive = true
    };

    // ── Decisions ──

    private static List<ApprovalDecision> SeedDecisions(DateTime now, List<ApprovalRequest> requests)
    {
        return
        [
            // Req3 — ManualReversal partially approved (1 of 2)
            Decision(Ids.Req3, Ids.FinanceManager1, "finance-manager", DecisionType.Approved, 1,
                "Verified duplicate settlement — reversal justified", now.AddDays(-1).AddHours(2)),

            // Req4 — SettlementOverride L1 approved
            Decision(Ids.Req4, Ids.OpsLead, "ops-lead", DecisionType.Approved, 1,
                "FX rate discrepancy confirmed", now.AddDays(-2).AddHours(3)),

            // Req5 — BulkPayout fully approved (L1 + L2)
            Decision(Ids.Req5, Ids.FinanceManager2, "finance-manager", DecisionType.Approved, 1,
                "Batch validated — amounts match payroll file", now.AddDays(-3).AddHours(1)),
            Decision(Ids.Req5, Ids.FinanceDirector, "finance-director", DecisionType.Approved, 2,
                "Final approval — within budget allocation", now.AddDays(-3).AddHours(4)),

            // Req6 — WalletAdjustment approved
            Decision(Ids.Req6, Ids.OpsManager, "ops-manager", DecisionType.Approved, 1,
                "Refund confirmed — failed top-up verified", now.AddDays(-5).AddHours(2)),

            // Req7 — ManualReversal rejected
            Decision(Ids.Req7, Ids.TreasuryOfficer, "treasury-officer", DecisionType.Rejected, 1,
                "Insufficient evidence — chargeback process should be used", now.AddDays(-6).AddHours(3))
        ];
    }

    private static ApprovalDecision Decision(
        Guid requestId, string userId, string role, DecisionType decision,
        int level, string reason, DateTime timestamp) => new()
    {
        Id = Guid.NewGuid(), ApprovalRequestId = requestId,
        DecidedByUserId = userId, DecidedByRole = role,
        Decision = decision, Level = level, Reason = reason,
        IpAddress = "10.0.4.10", SessionId = $"sess-dec-{Guid.NewGuid().ToString()[..8]}",
        Timestamp = timestamp
    };

    // ── Audit Logs ──

    private static List<ApprovalAuditLog> SeedAuditLogs(DateTime now, List<ApprovalRequest> requests)
    {
        var logs = new List<ApprovalAuditLog>();

        // Every request has a Submitted log
        foreach (var req in requests)
        {
            logs.Add(AuditLog(req.Id, "Submitted", req.RequestedByUserId, req.CreatedOn!.Value,
                "", "Pending", $"Request submitted for {req.EntityType}/{req.EntityId}", req.CorrelationId));
        }

        // Req3 — partially approved
        logs.Add(AuditLog(Ids.Req3, "Approved", Ids.FinanceManager1, now.AddDays(-1).AddHours(2),
            "Pending", "PartiallyApproved", "Verified duplicate settlement", "corr-mr-0033"));

        // Req4 — partially approved at L1
        logs.Add(AuditLog(Ids.Req4, "Approved", Ids.OpsLead, now.AddDays(-2).AddHours(3),
            "Pending", "PartiallyApproved", "FX rate discrepancy confirmed", "corr-so-0012"));

        // Req5 — L1 approved then L2 approved
        logs.Add(AuditLog(Ids.Req5, "Approved", Ids.FinanceManager2, now.AddDays(-3).AddHours(1),
            "Pending", "PartiallyApproved", "Batch validated", "corr-bp-0398"));
        logs.Add(AuditLog(Ids.Req5, "Approved", Ids.FinanceDirector, now.AddDays(-3).AddHours(4),
            "PartiallyApproved", "Approved", "Final approval", "corr-bp-0398"));

        // Req6 — approved
        logs.Add(AuditLog(Ids.Req6, "Approved", Ids.OpsManager, now.AddDays(-5).AddHours(2),
            "Pending", "Approved", "Refund confirmed", "corr-wa-1055"));

        // Req7 — rejected
        logs.Add(AuditLog(Ids.Req7, "Rejected", Ids.TreasuryOfficer, now.AddDays(-6).AddHours(3),
            "Pending", "Rejected", "Insufficient evidence", "corr-mr-0028"));

        // Req8 — expired
        logs.Add(AuditLog(Ids.Req8, "Expired", "System", now.AddDays(-8),
            "Pending", "Expired", "Request expired after 48h timeout", "corr-bp-0310"));

        return logs;
    }

    private static ApprovalAuditLog AuditLog(
        Guid requestId, string action, string performedBy, DateTime performedAt,
        string previousStatus, string newStatus, string details, string correlationId) => new()
    {
        Id = Guid.NewGuid(), ApprovalRequestId = requestId,
        Action = action, PerformedBy = performedBy, PerformedAt = performedAt,
        PreviousStatus = previousStatus, NewStatus = newStatus,
        Details = details, IpAddress = "10.0.1.50", CorrelationId = correlationId
    };

    // ── Policy Audit Logs ──

    private static List<PolicyAuditLog> SeedPolicyAuditLogs(DateTime now, string adminUser, List<ApprovalPolicy> policies)
    {
        return policies.Select(p => new PolicyAuditLog
        {
            Id = Guid.NewGuid(), PolicyId = p.Id,
            Action = "Created", PerformedBy = adminUser, PerformedAt = p.CreatedOn!.Value,
            PreviousValues = "",
            NewValues = JsonSerializer.Serialize(new
            {
                EntityType = p.EntityType.ToString(),
                Mode = p.Mode.ToString(),
                p.RequiredApprovals,
                p.MaxLevel,
                p.IsActive
            }),
            IpAddress = "10.0.0.1"
        }).ToList();
    }
}
