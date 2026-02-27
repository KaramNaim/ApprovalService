# ApprovalService -- Technical Design Document

Version: 1.0\
Owner: Backend Team\
Architecture Style: Clean Architecture + Event-Driven (MassTransit +
RabbitMQ)\
Database: SQL Server (EF Core)

------------------------------------------------------------------------

# 1. Purpose

The ApprovalService is a dedicated microservice responsible for
handling all Maker-Checker (dual-control) workflows across the system.

It ensures that high-risk operations are:

-   Not executed immediately
-   Properly reviewed
-   Approved by authorized users
-   Fully audited
-   Event-driven and resilient

------------------------------------------------------------------------

# 2. Scope (What Requires Approval)

## Critical Operations

-   Bulk payout uploads
-   Float/wallet adjustments
-   Manual reversal of advance credit
-   Any manual financial override
-   Any operation marked as "High Risk"

------------------------------------------------------------------------

# 3. High-Level Architecture

## Event-Driven Model

Core / Payments\
↓ Publish: SubmitApprovalRequest\
RabbitMQ\
↓\
ApprovalService (Consumer)\
↓ Publish: ApprovalApproved / ApprovalRejected\
RabbitMQ\
↓\
Core / Payments (Consumer)

Important:

-   ApprovalService does NOT execute financial logic.
-   Core/Payments do NOT execute logic before approval.

------------------------------------------------------------------------

# 4. Clean Architecture Structure (.NET)

## Solution Structure

ApprovalService\
├─ Api\
├─ Application\
├─ Domain\
├─ Infrastructure\
└─ Contracts

### Domain Layer Responsibilities

Contains:

-   ApprovalRequest entity
-   ApprovalDecision entity
-   ApprovalMode (Single / Multi / Hierarchy)
-   ApprovalStatus
-   Business rules
-   Domain events

No EF Core.\
No RabbitMQ.\
No external dependencies.

### Application Layer Responsibilities

Contains:

-   SubmitApprovalRequest handler
-   ApproveRequest handler
-   RejectRequest handler
-   Interfaces:
    -   IApprovalRepository
    -   IIntegrationEventPublisher

Handles use-case orchestration.

### Infrastructure Layer Responsibilities

Contains:

-   EF Core DbContext
-   Repository implementations
-   MassTransit configuration
-   RabbitMQ consumers
-   Event publishing

------------------------------------------------------------------------

# 5. Integration Contract

## Message: SubmitApprovalRequest

Published by Core/Payments.

``` csharp
SubmitApprovalRequestV1
{
    Guid ApprovalRequestId,
    ApprovalEntityType EntityType,
    string EntityId,
    string RequestedBy,
    ApprovalMode Mode,
    int RequiredApprovals,
    int? MaxLevel,
    decimal? Amount,
    string Currency,
    string CorrelationId
}
```

## Events Published by ApprovalService

-   ApprovalRequestedV1
-   ApprovalApprovedV1
-   ApprovalRejectedV1

------------------------------------------------------------------------

# 6. Developer Flow -- Core / Payments Side

## Step 1 --- Create Business Record

When user performs risky action (Example: Bulk upload):

1.  Save batch in DB
2.  Set Status = PendingApproval
3.  Generate ApprovalRequestId

## Step 2 --- Publish Approval Request

Core publishes SubmitApprovalRequestV1.

Core must NOT execute financial logic.

## Step 3 --- Wait for Approval Event

Core consumes ApprovalApprovedV1.

When received:

1.  Validate status still PendingApproval
2.  Execute business logic
3.  Update status to Executed

------------------------------------------------------------------------

# 7. Developer Flow -- ApprovalService Side

## On SubmitApprovalRequestV1

1.  Create ApprovalRequest record
2.  Set Status = Pending
3.  Notify approvers (future integration with NotificationService)
4.  Publish ApprovalRequested event

## On Approve API Call

1.  Validate user has permission
2.  Add ApprovalDecision
3.  Evaluate workflow (Single/Multi/Hierarchy)
4.  If fully approved:
    -   Set Status = Approved
    -   Publish ApprovalApprovedV1

------------------------------------------------------------------------

# 8. Approval Modes

## Single Approval

One approval required.

## Multi Approval

N approvals required (e.g., 2 out of 3 managers).

## Hierarchy Approval

Sequential approval by levels: - Level 1 → Supervisor - Level 2 →
Manager - Level 3 → Finance Head

------------------------------------------------------------------------

# 9. Rules: When To Trigger Approval

Core/Payments MUST trigger approval:

-   Before modifying balances
-   Before executing payouts
-   Before reversing financial records
-   Before settlement operations

Execution must always be AFTER ApprovalApproved event.

------------------------------------------------------------------------

# 10. Idempotency & Safety

Core must ensure:

-   Business logic is executed only once
-   ApprovalApproved event processed safely
-   Status validation before execution

ApprovalService must ensure:

-   Same user cannot approve twice
-   Same ApprovalRequestId not duplicated
-   Full audit trail stored

------------------------------------------------------------------------

# 11. Database (High-Level)

## ApprovalRequest

-   Id
-   EntityType
-   EntityId
-   RequestedBy
-   Status
-   Mode
-   RequiredApprovals
-   CurrentLevel
-   CreatedAt

## ApprovalDecision

-   Id
-   ApprovalRequestId
-   DecidedBy
-   Decision
-   Level
-   Timestamp

------------------------------------------------------------------------

# 12. Non-Functional Requirements

-   Asynchronous processing
-   Retry support via RabbitMQ
-   Dead Letter Queue enabled
-   Audit-ready
-   Immutable decision records
-   CorrelationId for tracing
-   Compatible with OpenTelemetry

------------------------------------------------------------------------

# 13. Important Rules

-   ApprovalService must NOT execute financial operations.
-   Core must NOT bypass approval for critical operations.
-   No synchronous dependency between services.
-   Everything must be event-driven.
-   Each service owns its data.
-   Communication only through contracts.

------------------------------------------------------------------------

# 14. Future Enhancements (Phase 2)

-   Escalation rules
-   SLA expiration
-   Auto-rejection on timeout
-   Rule engine (amount-based approval)
-   UI dashboard for pending approvals
-   Integration with NotificationService

------------------------------------------------------------------------

# Final Responsibility Matrix

  Responsibility            Core/Payments   ApprovalService
  ------------------------- --------------- -----------------
  Detect risky action       Yes             No
  Request approval          Yes             No
  Store approval workflow   No              Yes
  Manage approval logic     No              Yes
  Execute financial logic   Yes             No
  Publish approval result   No              Yes

------------------------------------------------------------------------

# Conclusion

ApprovalService introduces:

-   Proper dual control
-   Financial governance
-   Audit compliance
-   Microservice decoupling
-   Enterprise-grade control layer

This architecture aligns with fintech best practices and supports
scalable, event-driven systems.
