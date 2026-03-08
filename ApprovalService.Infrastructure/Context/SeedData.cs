using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Models;
using Newtonsoft.Json;

namespace ApprovalService.Infrastructure.Context;

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext context, ILogger logger)
    {
        if (await context.ApprovalPolicies.AnyAsync())
        {
            logger.LogInformation("Seed data already exists — skipping");
            return;
        }

        logger.LogInformation("Seeding development data...");

        // ── Stable GUIDs for referential integrity ──
        // Users
        var adminUser = "a1b2c3d4-0000-0000-0000-000000000001";
        var financeManager1 = "a1b2c3d4-0000-0000-0000-000000000010";
        var financeManager2 = "a1b2c3d4-0000-0000-0000-000000000011";
        var financeDirector = "a1b2c3d4-0000-0000-0000-000000000020";
        var treasuryOfficer = "a1b2c3d4-0000-0000-0000-000000000030";
        var opsManager = "a1b2c3d4-0000-0000-0000-000000000040";
        var opsLead = "a1b2c3d4-0000-0000-0000-000000000041";
        var maker1 = "a1b2c3d4-0000-0000-0000-000000000100";
        var maker2 = "a1b2c3d4-0000-0000-0000-000000000101";
        var maker3 = "a1b2c3d4-0000-0000-0000-000000000102";

        // Policies
        var bulkPayoutPolicyId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        var walletAdjPolicyId = Guid.Parse("10000000-0000-0000-0000-000000000002");
        var manualReversalPolicyId = Guid.Parse("10000000-0000-0000-0000-000000000003");
        var floatAdjPolicyId = Guid.Parse("10000000-0000-0000-0000-000000000004");
        var settlementPolicyId = Guid.Parse("10000000-0000-0000-0000-000000000005");

        // Requests
        var req1Id = Guid.Parse("20000000-0000-0000-0000-000000000001");
        var req2Id = Guid.Parse("20000000-0000-0000-0000-000000000002");
        var req3Id = Guid.Parse("20000000-0000-0000-0000-000000000003");
        var req4Id = Guid.Parse("20000000-0000-0000-0000-000000000004");
        var req5Id = Guid.Parse("20000000-0000-0000-0000-000000000005");
        var req6Id = Guid.Parse("20000000-0000-0000-0000-000000000006");
        var req7Id = Guid.Parse("20000000-0000-0000-0000-000000000007");
        var req8Id = Guid.Parse("20000000-0000-0000-0000-000000000008");
        var req9Id = Guid.Parse("20000000-0000-0000-0000-000000000009");
        var req10Id = Guid.Parse("20000000-0000-0000-0000-000000000010");

        var now = DateTime.UtcNow;

        // ═══════════════════════════════════════════
        // 1. APPROVAL POLICIES (5 — one per entity type)
        // ═══════════════════════════════════════════

        var policies = new List<ApprovalPolicy>
        {
            new()
            {
                Id = bulkPayoutPolicyId,
                EntityType = ApprovalEntityType.BulkPayout,
                Mode = ApprovalMode.Hierarchy,
                RequiredApprovals = 2,
                MaxLevel = 2,
                IsActive = true,
                CreatedOn = now.AddDays(-30),
                CreatedBy = Guid.Parse(adminUser)
            },
            new()
            {
                Id = walletAdjPolicyId,
                EntityType = ApprovalEntityType.WalletAdjustment,
                Mode = ApprovalMode.Single,
                RequiredApprovals = 1,
                MaxLevel = 1,
                IsActive = true,
                CreatedOn = now.AddDays(-28),
                CreatedBy = Guid.Parse(adminUser)
            },
            new()
            {
                Id = manualReversalPolicyId,
                EntityType = ApprovalEntityType.ManualReversal,
                Mode = ApprovalMode.Multi,
                RequiredApprovals = 2,
                MaxLevel = 1,
                IsActive = true,
                CreatedOn = now.AddDays(-25),
                CreatedBy = Guid.Parse(adminUser)
            },
            new()
            {
                Id = floatAdjPolicyId,
                EntityType = ApprovalEntityType.FloatAdjustment,
                Mode = ApprovalMode.Single,
                RequiredApprovals = 1,
                MaxLevel = 1,
                IsActive = true,
                CreatedOn = now.AddDays(-20),
                CreatedBy = Guid.Parse(adminUser)
            },
            new()
            {
                Id = settlementPolicyId,
                EntityType = ApprovalEntityType.SettlementOverride,
                Mode = ApprovalMode.Hierarchy,
                RequiredApprovals = 3,
                MaxLevel = 3,
                IsActive = true,
                CreatedOn = now.AddDays(-15),
                CreatedBy = Guid.Parse(adminUser)
            }
        };

        await context.ApprovalPolicies.AddRangeAsync(policies);

        // ═══════════════════════════════════════════
        // 2. ROUTING RULES
        // ═══════════════════════════════════════════

        var routingRules = new List<ApprovalRoutingRule>
        {
            // BulkPayout (Hierarchy: L1=finance-manager, L2=finance-director)
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = bulkPayoutPolicyId, ApprovalLevel = 1, AllowedRole = "finance-manager", CreatedOn = now.AddDays(-30), IsActive = true },
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = bulkPayoutPolicyId, ApprovalLevel = 2, AllowedRole = "finance-director", CreatedOn = now.AddDays(-30), IsActive = true },

            // WalletAdjustment (Single: L1=ops-manager or ops-lead)
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = walletAdjPolicyId, ApprovalLevel = 1, AllowedRole = "ops-manager", CreatedOn = now.AddDays(-28), IsActive = true },
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = walletAdjPolicyId, ApprovalLevel = 1, AllowedRole = "ops-lead", CreatedOn = now.AddDays(-28), IsActive = true },

            // ManualReversal (Multi: L1=finance-manager or treasury-officer, needs 2 approvals)
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = manualReversalPolicyId, ApprovalLevel = 1, AllowedRole = "finance-manager", CreatedOn = now.AddDays(-25), IsActive = true },
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = manualReversalPolicyId, ApprovalLevel = 1, AllowedRole = "treasury-officer", CreatedOn = now.AddDays(-25), IsActive = true },

            // FloatAdjustment (Single: L1=treasury-officer)
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = floatAdjPolicyId, ApprovalLevel = 1, AllowedRole = "treasury-officer", CreatedOn = now.AddDays(-20), IsActive = true },

            // SettlementOverride (Hierarchy: L1=ops-lead, L2=finance-manager, L3=compliance-officer)
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = settlementPolicyId, ApprovalLevel = 1, AllowedRole = "ops-lead", CreatedOn = now.AddDays(-15), IsActive = true },
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = settlementPolicyId, ApprovalLevel = 2, AllowedRole = "finance-manager", CreatedOn = now.AddDays(-15), IsActive = true },
            new() { Id = Guid.NewGuid(), ApprovalPolicyId = settlementPolicyId, ApprovalLevel = 3, AllowedRole = "compliance-officer", CreatedOn = now.AddDays(-15), IsActive = true }
        };

        await context.ApprovalRoutingRules.AddRangeAsync(routingRules);

        // ═══════════════════════════════════════════
        // 3. APPROVAL REQUESTS (10 — mixed statuses)
        // ═══════════════════════════════════════════

        var requests = new List<ApprovalRequest>
        {
            // ── Pending requests (awaiting first approval) ──
            new()
            {
                Id = req1Id,
                EntityType = ApprovalEntityType.BulkPayout,
                EntityId = "BP-2026-0451",
                RequestedByUserId = maker1,
                RequestedByRole = "finance-analyst",
                RequestedByIpAddress = "10.0.1.50",
                RequestedBySessionId = "sess-ab01",
                Status = ApprovalStatus.Pending,
                Mode = ApprovalMode.Hierarchy,
                RequiredApprovals = 2,
                CurrentLevel = 0,
                Amount = 125000.00m,
                Currency = "USD",
                CorrelationId = "corr-bp-0451",
                PolicyVersion = bulkPayoutPolicyId.ToString(),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["batchId"] = "BATCH-2026-0451",
                    ["recipientCount"] = "342",
                    ["paymentMethod"] = "ACH",
                    ["region"] = "US-East"
                }),
                CreatedOn = now.AddHours(-6),
                IsActive = true
            },
            new()
            {
                Id = req2Id,
                EntityType = ApprovalEntityType.WalletAdjustment,
                EntityId = "WA-2026-1102",
                RequestedByUserId = maker2,
                RequestedByRole = "support-agent",
                RequestedByIpAddress = "10.0.2.15",
                RequestedBySessionId = "sess-cd02",
                Status = ApprovalStatus.Pending,
                Mode = ApprovalMode.Single,
                RequiredApprovals = 1,
                CurrentLevel = 0,
                Amount = 500.00m,
                Currency = "EUR",
                CorrelationId = "corr-wa-1102",
                PolicyVersion = walletAdjPolicyId.ToString(),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["walletId"] = "W-9923-EU",
                    ["reason"] = "Customer goodwill credit — service outage 2026-03-05",
                    ["ticketId"] = "SUP-44821"
                }),
                CreatedOn = now.AddHours(-3),
                IsActive = true
            },
            new()
            {
                Id = req3Id,
                EntityType = ApprovalEntityType.FloatAdjustment,
                EntityId = "FA-2026-0087",
                RequestedByUserId = maker3,
                RequestedByRole = "treasury-analyst",
                RequestedByIpAddress = "10.0.3.22",
                RequestedBySessionId = "sess-ef03",
                Status = ApprovalStatus.Pending,
                Mode = ApprovalMode.Single,
                RequiredApprovals = 1,
                CurrentLevel = 0,
                Amount = 75000.00m,
                Currency = "GBP",
                CorrelationId = "corr-fa-0087",
                PolicyVersion = floatAdjPolicyId.ToString(),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["poolId"] = "FLOAT-GBP-01",
                    ["adjustmentType"] = "TopUp",
                    ["fundingSource"] = "Treasury Reserve"
                }),
                CreatedOn = now.AddHours(-1),
                IsActive = true
            },

            // ── Partially approved (in-progress multi/hierarchy) ──
            new()
            {
                Id = req4Id,
                EntityType = ApprovalEntityType.ManualReversal,
                EntityId = "MR-2026-0033",
                RequestedByUserId = maker1,
                RequestedByRole = "finance-analyst",
                RequestedByIpAddress = "10.0.1.50",
                RequestedBySessionId = "sess-gh04",
                Status = ApprovalStatus.PartiallyApproved,
                Mode = ApprovalMode.Multi,
                RequiredApprovals = 2,
                CurrentLevel = 0,
                Amount = 8200.50m,
                Currency = "USD",
                CorrelationId = "corr-mr-0033",
                PolicyVersion = manualReversalPolicyId.ToString(),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["originalTxnId"] = "TXN-2026-887431",
                    ["reversalReason"] = "Duplicate settlement — merchant MERCH-4401",
                    ["merchantId"] = "MERCH-4401"
                }),
                CreatedOn = now.AddDays(-1),
                IsActive = true
            },
            new()
            {
                Id = req5Id,
                EntityType = ApprovalEntityType.SettlementOverride,
                EntityId = "SO-2026-0012",
                RequestedByUserId = maker2,
                RequestedByRole = "settlement-analyst",
                RequestedByIpAddress = "10.0.2.15",
                RequestedBySessionId = "sess-ij05",
                Status = ApprovalStatus.PartiallyApproved,
                Mode = ApprovalMode.Hierarchy,
                RequiredApprovals = 3,
                CurrentLevel = 1,
                Amount = 430000.00m,
                Currency = "USD",
                CorrelationId = "corr-so-0012",
                PolicyVersion = settlementPolicyId.ToString(),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["settlementId"] = "STL-2026-03-06-001",
                    ["overrideReason"] = "FX rate correction — GBP/USD settlement batch",
                    ["originalAmount"] = "428500.00",
                    ["correctedAmount"] = "430000.00"
                }),
                CreatedOn = now.AddDays(-2),
                IsActive = true
            },

            // ── Approved (completed successfully) ──
            new()
            {
                Id = req6Id,
                EntityType = ApprovalEntityType.BulkPayout,
                EntityId = "BP-2026-0398",
                RequestedByUserId = maker3,
                RequestedByRole = "finance-analyst",
                RequestedByIpAddress = "10.0.3.22",
                RequestedBySessionId = "sess-kl06",
                Status = ApprovalStatus.Approved,
                Mode = ApprovalMode.Hierarchy,
                RequiredApprovals = 2,
                CurrentLevel = 2,
                Amount = 67000.00m,
                Currency = "USD",
                CorrelationId = "corr-bp-0398",
                PolicyVersion = bulkPayoutPolicyId.ToString(),
                CompletedAt = now.AddDays(-3).AddHours(4),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["batchId"] = "BATCH-2026-0398",
                    ["recipientCount"] = "128",
                    ["paymentMethod"] = "Wire"
                }),
                CreatedOn = now.AddDays(-4),
                IsActive = true
            },
            new()
            {
                Id = req7Id,
                EntityType = ApprovalEntityType.WalletAdjustment,
                EntityId = "WA-2026-1055",
                RequestedByUserId = maker1,
                RequestedByRole = "support-agent",
                RequestedByIpAddress = "10.0.1.50",
                RequestedBySessionId = "sess-mn07",
                Status = ApprovalStatus.Approved,
                Mode = ApprovalMode.Single,
                RequiredApprovals = 1,
                CurrentLevel = 0,
                Amount = 150.00m,
                Currency = "EUR",
                CorrelationId = "corr-wa-1055",
                PolicyVersion = walletAdjPolicyId.ToString(),
                CompletedAt = now.AddDays(-5).AddHours(2),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["walletId"] = "W-8811-EU",
                    ["reason"] = "Refund for failed top-up",
                    ["ticketId"] = "SUP-44102"
                }),
                CreatedOn = now.AddDays(-5),
                IsActive = true
            },

            // ── Rejected ──
            new()
            {
                Id = req8Id,
                EntityType = ApprovalEntityType.ManualReversal,
                EntityId = "MR-2026-0028",
                RequestedByUserId = maker2,
                RequestedByRole = "finance-analyst",
                RequestedByIpAddress = "10.0.2.15",
                RequestedBySessionId = "sess-op08",
                Status = ApprovalStatus.Rejected,
                Mode = ApprovalMode.Multi,
                RequiredApprovals = 2,
                CurrentLevel = 0,
                Amount = 15400.00m,
                Currency = "USD",
                CorrelationId = "corr-mr-0028",
                PolicyVersion = manualReversalPolicyId.ToString(),
                CompletedAt = now.AddDays(-6).AddHours(3),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["originalTxnId"] = "TXN-2026-776210",
                    ["reversalReason"] = "Customer dispute — unauthorized charge claim"
                }),
                CreatedOn = now.AddDays(-7),
                IsActive = true
            },

            // ── Expired ──
            new()
            {
                Id = req9Id,
                EntityType = ApprovalEntityType.BulkPayout,
                EntityId = "BP-2026-0310",
                RequestedByUserId = maker3,
                RequestedByRole = "finance-analyst",
                RequestedByIpAddress = "10.0.3.22",
                RequestedBySessionId = "sess-qr09",
                Status = ApprovalStatus.Expired,
                Mode = ApprovalMode.Hierarchy,
                RequiredApprovals = 2,
                CurrentLevel = 0,
                Amount = 220000.00m,
                Currency = "USD",
                CorrelationId = "corr-bp-0310",
                PolicyVersion = bulkPayoutPolicyId.ToString(),
                CompletedAt = now.AddDays(-8),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["batchId"] = "BATCH-2026-0310",
                    ["recipientCount"] = "567",
                    ["paymentMethod"] = "ACH"
                }),
                CreatedOn = now.AddDays(-10),
                IsActive = true
            },

            // ── Another pending (SettlementOverride) ──
            new()
            {
                Id = req10Id,
                EntityType = ApprovalEntityType.SettlementOverride,
                EntityId = "SO-2026-0015",
                RequestedByUserId = maker1,
                RequestedByRole = "settlement-analyst",
                RequestedByIpAddress = "10.0.1.50",
                RequestedBySessionId = "sess-st10",
                Status = ApprovalStatus.Pending,
                Mode = ApprovalMode.Hierarchy,
                RequiredApprovals = 3,
                CurrentLevel = 0,
                Amount = 185000.00m,
                Currency = "GBP",
                CorrelationId = "corr-so-0015",
                PolicyVersion = settlementPolicyId.ToString(),
                Metadata = JsonConvert.SerializeObject(new Dictionary<string, string>
                {
                    ["settlementId"] = "STL-2026-03-07-003",
                    ["overrideReason"] = "Late settlement file — partner bank HSBC",
                    ["originalDueDate"] = "2026-03-07",
                    ["revisedDueDate"] = "2026-03-08"
                }),
                CreatedOn = now.AddMinutes(-30),
                IsActive = true
            }
        };

        await context.ApprovalRequests.AddRangeAsync(requests);
        await context.SaveChangesAsync();

        // ═══════════════════════════════════════════
        // 4. APPROVAL DECISIONS
        // ═══════════════════════════════════════════

        var decisions = new List<ApprovalDecision>
        {
            // req4 (ManualReversal, Multi, PartiallyApproved) — 1 of 2 approvals done
            new()
            {
                Id = Guid.NewGuid(),
                ApprovalRequestId = req4Id,
                DecidedByUserId = financeManager1,
                DecidedByRole = "finance-manager",
                Decision = DecisionType.Approved,
                Level = 1,
                Reason = "Verified duplicate settlement — reversal justified",
                IpAddress = "10.0.4.10",
                SessionId = "sess-dec-01",
                Timestamp = now.AddDays(-1).AddHours(2)
            },

            // req5 (SettlementOverride, Hierarchy, PartiallyApproved at L1) — L1 done
            new()
            {
                Id = Guid.NewGuid(),
                ApprovalRequestId = req5Id,
                DecidedByUserId = opsLead,
                DecidedByRole = "ops-lead",
                Decision = DecisionType.Approved,
                Level = 1,
                Reason = "FX rate discrepancy confirmed — correction needed",
                IpAddress = "10.0.5.20",
                SessionId = "sess-dec-02",
                Timestamp = now.AddDays(-2).AddHours(3)
            },

            // req6 (BulkPayout, Hierarchy, Approved) — L1 + L2 done
            new()
            {
                Id = Guid.NewGuid(),
                ApprovalRequestId = req6Id,
                DecidedByUserId = financeManager2,
                DecidedByRole = "finance-manager",
                Decision = DecisionType.Approved,
                Level = 1,
                Reason = "Batch validated — amounts match payroll file",
                IpAddress = "10.0.4.11",
                SessionId = "sess-dec-03",
                Timestamp = now.AddDays(-3).AddHours(1)
            },
            new()
            {
                Id = Guid.NewGuid(),
                ApprovalRequestId = req6Id,
                DecidedByUserId = financeDirector,
                DecidedByRole = "finance-director",
                Decision = DecisionType.Approved,
                Level = 2,
                Reason = "Final approval — within budget allocation",
                IpAddress = "10.0.4.20",
                SessionId = "sess-dec-04",
                Timestamp = now.AddDays(-3).AddHours(4)
            },

            // req7 (WalletAdjustment, Single, Approved) — 1 approval
            new()
            {
                Id = Guid.NewGuid(),
                ApprovalRequestId = req7Id,
                DecidedByUserId = opsManager,
                DecidedByRole = "ops-manager",
                Decision = DecisionType.Approved,
                Level = 1,
                Reason = "Refund confirmed — failed top-up verified in payment logs",
                IpAddress = "10.0.5.40",
                SessionId = "sess-dec-05",
                Timestamp = now.AddDays(-5).AddHours(2)
            },

            // req8 (ManualReversal, Multi, Rejected) — rejected by first reviewer
            new()
            {
                Id = Guid.NewGuid(),
                ApprovalRequestId = req8Id,
                DecidedByUserId = treasuryOfficer,
                DecidedByRole = "treasury-officer",
                Decision = DecisionType.Rejected,
                Level = 1,
                Reason = "Insufficient evidence for unauthorized charge claim — chargeback process should be used instead",
                IpAddress = "10.0.6.30",
                SessionId = "sess-dec-06",
                Timestamp = now.AddDays(-6).AddHours(3)
            }
        };

        await context.ApprovalDecisions.AddRangeAsync(decisions);

        // ═══════════════════════════════════════════
        // 5. APPROVAL AUDIT LOGS
        // ═══════════════════════════════════════════

        var auditLogs = new List<ApprovalAuditLog>
        {
            // req1 — Submitted
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req1Id, Action = "Submitted", PerformedBy = maker1, PerformedAt = now.AddHours(-6), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for BulkPayout/BP-2026-0451", IpAddress = "10.0.1.50", CorrelationId = "corr-bp-0451" },

            // req2 — Submitted
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req2Id, Action = "Submitted", PerformedBy = maker2, PerformedAt = now.AddHours(-3), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for WalletAdjustment/WA-2026-1102", IpAddress = "10.0.2.15", CorrelationId = "corr-wa-1102" },

            // req3 — Submitted
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req3Id, Action = "Submitted", PerformedBy = maker3, PerformedAt = now.AddHours(-1), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for FloatAdjustment/FA-2026-0087", IpAddress = "10.0.3.22", CorrelationId = "corr-fa-0087" },

            // req4 — Submitted + Approved (partially)
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req4Id, Action = "Submitted", PerformedBy = maker1, PerformedAt = now.AddDays(-1), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for ManualReversal/MR-2026-0033", IpAddress = "10.0.1.50", CorrelationId = "corr-mr-0033" },
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req4Id, Action = "Approved", PerformedBy = financeManager1, PerformedAt = now.AddDays(-1).AddHours(2), PreviousStatus = "Pending", NewStatus = "PartiallyApproved", Details = "Verified duplicate settlement — reversal justified", IpAddress = "10.0.4.10", CorrelationId = "corr-mr-0033" },

            // req5 — Submitted + Approved L1 (partially)
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req5Id, Action = "Submitted", PerformedBy = maker2, PerformedAt = now.AddDays(-2), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for SettlementOverride/SO-2026-0012", IpAddress = "10.0.2.15", CorrelationId = "corr-so-0012" },
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req5Id, Action = "Approved", PerformedBy = opsLead, PerformedAt = now.AddDays(-2).AddHours(3), PreviousStatus = "Pending", NewStatus = "PartiallyApproved", Details = "FX rate discrepancy confirmed — correction needed", IpAddress = "10.0.5.20", CorrelationId = "corr-so-0012" },

            // req6 — Full lifecycle: Submitted → L1 Approved → L2 Approved
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req6Id, Action = "Submitted", PerformedBy = maker3, PerformedAt = now.AddDays(-4), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for BulkPayout/BP-2026-0398", IpAddress = "10.0.3.22", CorrelationId = "corr-bp-0398" },
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req6Id, Action = "Approved", PerformedBy = financeManager2, PerformedAt = now.AddDays(-3).AddHours(1), PreviousStatus = "Pending", NewStatus = "PartiallyApproved", Details = "Batch validated — amounts match payroll file", IpAddress = "10.0.4.11", CorrelationId = "corr-bp-0398" },
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req6Id, Action = "Approved", PerformedBy = financeDirector, PerformedAt = now.AddDays(-3).AddHours(4), PreviousStatus = "PartiallyApproved", NewStatus = "Approved", Details = "Final approval — within budget allocation", IpAddress = "10.0.4.20", CorrelationId = "corr-bp-0398" },

            // req7 — Submitted → Approved
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req7Id, Action = "Submitted", PerformedBy = maker1, PerformedAt = now.AddDays(-5), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for WalletAdjustment/WA-2026-1055", IpAddress = "10.0.1.50", CorrelationId = "corr-wa-1055" },
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req7Id, Action = "Approved", PerformedBy = opsManager, PerformedAt = now.AddDays(-5).AddHours(2), PreviousStatus = "Pending", NewStatus = "Approved", Details = "Refund confirmed — failed top-up verified in payment logs", IpAddress = "10.0.5.40", CorrelationId = "corr-wa-1055" },

            // req8 — Submitted → Rejected
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req8Id, Action = "Submitted", PerformedBy = maker2, PerformedAt = now.AddDays(-7), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for ManualReversal/MR-2026-0028", IpAddress = "10.0.2.15", CorrelationId = "corr-mr-0028" },
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req8Id, Action = "Rejected", PerformedBy = treasuryOfficer, PerformedAt = now.AddDays(-6).AddHours(3), PreviousStatus = "Pending", NewStatus = "Rejected", Details = "Insufficient evidence — chargeback process should be used instead", IpAddress = "10.0.6.30", CorrelationId = "corr-mr-0028" },

            // req9 — Submitted → Expired
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req9Id, Action = "Submitted", PerformedBy = maker3, PerformedAt = now.AddDays(-10), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for BulkPayout/BP-2026-0310", IpAddress = "10.0.3.22", CorrelationId = "corr-bp-0310" },
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req9Id, Action = "Expired", PerformedBy = "System", PerformedAt = now.AddDays(-8), PreviousStatus = "Pending", NewStatus = "Expired", Details = "Request expired after 48h timeout", IpAddress = "", CorrelationId = "corr-bp-0310" },

            // req10 — Submitted
            new() { Id = Guid.NewGuid(), ApprovalRequestId = req10Id, Action = "Submitted", PerformedBy = maker1, PerformedAt = now.AddMinutes(-30), PreviousStatus = "", NewStatus = "Pending", Details = "Approval request submitted for SettlementOverride/SO-2026-0015", IpAddress = "10.0.1.50", CorrelationId = "corr-so-0015" }
        };

        await context.ApprovalAuditLogs.AddRangeAsync(auditLogs);

        // ═══════════════════════════════════════════
        // 6. POLICY AUDIT LOGS
        // ═══════════════════════════════════════════

        var policyAuditLogs = new List<PolicyAuditLog>
        {
            new()
            {
                Id = Guid.NewGuid(),
                PolicyId = bulkPayoutPolicyId,
                Action = "Created",
                PerformedBy = adminUser,
                PerformedAt = now.AddDays(-30),
                PreviousValues = "",
                NewValues = JsonConvert.SerializeObject(new { EntityType = "BulkPayout", Mode = "Hierarchy", RequiredApprovals = 2, MaxLevel = 2, IsActive = true, RoutingRules = new[] { new { ApprovalLevel = 1, AllowedRole = "finance-manager" }, new { ApprovalLevel = 2, AllowedRole = "finance-director" } } }),
                IpAddress = "10.0.0.1"
            },
            new()
            {
                Id = Guid.NewGuid(),
                PolicyId = walletAdjPolicyId,
                Action = "Created",
                PerformedBy = adminUser,
                PerformedAt = now.AddDays(-28),
                PreviousValues = "",
                NewValues = JsonConvert.SerializeObject(new { EntityType = "WalletAdjustment", Mode = "Single", RequiredApprovals = 1, MaxLevel = 1, IsActive = true, RoutingRules = new[] { new { ApprovalLevel = 1, AllowedRole = "ops-manager" }, new { ApprovalLevel = 1, AllowedRole = "ops-lead" } } }),
                IpAddress = "10.0.0.1"
            },
            new()
            {
                Id = Guid.NewGuid(),
                PolicyId = manualReversalPolicyId,
                Action = "Created",
                PerformedBy = adminUser,
                PerformedAt = now.AddDays(-25),
                PreviousValues = "",
                NewValues = JsonConvert.SerializeObject(new { EntityType = "ManualReversal", Mode = "Multi", RequiredApprovals = 2, MaxLevel = 1, IsActive = true, RoutingRules = new[] { new { ApprovalLevel = 1, AllowedRole = "finance-manager" }, new { ApprovalLevel = 1, AllowedRole = "treasury-officer" } } }),
                IpAddress = "10.0.0.1"
            },
            new()
            {
                Id = Guid.NewGuid(),
                PolicyId = floatAdjPolicyId,
                Action = "Created",
                PerformedBy = adminUser,
                PerformedAt = now.AddDays(-20),
                PreviousValues = "",
                NewValues = JsonConvert.SerializeObject(new { EntityType = "FloatAdjustment", Mode = "Single", RequiredApprovals = 1, MaxLevel = 1, IsActive = true, RoutingRules = new[] { new { ApprovalLevel = 1, AllowedRole = "treasury-officer" } } }),
                IpAddress = "10.0.0.1"
            },
            new()
            {
                Id = Guid.NewGuid(),
                PolicyId = settlementPolicyId,
                Action = "Created",
                PerformedBy = adminUser,
                PerformedAt = now.AddDays(-15),
                PreviousValues = "",
                NewValues = JsonConvert.SerializeObject(new { EntityType = "SettlementOverride", Mode = "Hierarchy", RequiredApprovals = 3, MaxLevel = 3, IsActive = true, RoutingRules = new[] { new { ApprovalLevel = 1, AllowedRole = "ops-lead" }, new { ApprovalLevel = 2, AllowedRole = "finance-manager" }, new { ApprovalLevel = 3, AllowedRole = "compliance-officer" } } }),
                IpAddress = "10.0.0.1"
            }
        };

        await context.PolicyAuditLogs.AddRangeAsync(policyAuditLogs);
        await context.SaveChangesAsync();

        logger.LogInformation("Seed data complete: {Policies} policies, {Rules} routing rules, {Requests} requests, {Decisions} decisions, {AuditLogs} audit logs, {PolicyAuditLogs} policy audit logs",
            policies.Count, routingRules.Count, requests.Count, decisions.Count, auditLogs.Count, policyAuditLogs.Count);
    }
}
