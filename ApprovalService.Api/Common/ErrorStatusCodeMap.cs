using ApprovalService.Domain.Enums;

namespace ApprovalService.Api.Common;

public static class ErrorStatusCodeMap
{
    public static int ToHttpStatusCode(Error error) => error switch
    {
        Error.EntityNotFound => 404,
        Error.ApprovalPolicyNotFound => 404,

        Error.DuplicateEntry => 409,
        Error.DuplicateActivePolicy => 409,
        Error.DuplicateApproval => 409,
        Error.ConcurrencyConflict => 409,

        Error.InvalidInput => 400,
        Error.NullOrEmptyInput => 400,
        Error.ValidationFailed => 400,
        Error.InvalidStateTransition => 400,
        Error.TerminalState => 400,
        Error.LevelExceeded => 400,
        Error.MaxLevelExceeded => 400,
        Error.RequiredApprovalsExceeded => 400,
        Error.InvalidApprovalPolicy => 400,

        Error.UnauthorizedAccess => 401,

        Error.Forbidden => 403,
        Error.MakerCheckerViolation => 403,
        Error.ApproverNotAuthorized => 403,
        Error.OnlyMakerCanCancel => 403,
        Error.CannotDelegateToMaker => 400,
        Error.CannotDelegateToSelf => 400,

        Error.DatabaseError => 500,
        Error.MessagingError => 500,
        Error.ExternalServiceError => 502,

        _ => 500
    };
}
