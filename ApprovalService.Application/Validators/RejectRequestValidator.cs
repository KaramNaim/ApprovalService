using FluentValidation;
using ApprovalService.Application.DTO;

namespace ApprovalService.Application.Validators;

public class RejectRequestValidator : AbstractValidator<RejectRequestModel>
{
    public RejectRequestValidator()
    {
        RuleFor(x => x.ApprovalRequestId)
            .NotEmpty().WithMessage("ApprovalRequestId is required.");

        RuleFor(x => x.DecidedByUserId)
            .NotEmpty().WithMessage("DecidedByUserId is required.");

        RuleFor(x => x.DecidedByRole)
            .NotEmpty().WithMessage("DecidedByRole is required.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reason is required for rejection.");

        RuleFor(x => x.Level)
            .GreaterThanOrEqualTo(0).WithMessage("Level must be zero or positive.");
    }
}
