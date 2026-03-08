namespace ApprovalService.Domain.Enums;

public enum Error
{
    // General (1000-1099)
    None = 0,
    EntityNotFound = 1001,
    DuplicateEntry = 1002,
    NullOrEmptyInput = 1003,

    // Validation (1100-1199)
    InvalidInput = 1100,
    ValidationFailed = 1101,

    // Auth & Access (1200-1299)
    UnauthorizedAccess = 1200,
    Forbidden = 1201,
    RequestCancelled = 1202,

    // Approval Workflow (1300-1399)
    MakerCheckerViolation = 1300,
    DuplicateApproval = 1301,
    InvalidStateTransition = 1302,
    TerminalState = 1303,
    LevelExceeded = 1304,
    MaxLevelExceeded = 1305,
    RequiredApprovalsExceeded = 1306,
    ApproverNotAuthorized = 1307,
    OnlyMakerCanCancel = 1308,
    CannotDelegateToMaker = 1309,
    CannotDelegateToSelf = 1310,

    // Policy (1400-1499)
    ApprovalPolicyNotFound = 1400,
    InvalidApprovalPolicy = 1401,
    DuplicateActivePolicy = 1402,

    // Infrastructure (1500-1599)
    DatabaseError = 1500,
    MessagingError = 1501,
    ExternalServiceError = 1502,
    ConcurrencyConflict = 1503
}
