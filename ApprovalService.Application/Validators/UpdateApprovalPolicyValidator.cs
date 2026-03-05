using FluentValidation;
using ApprovalService.Application.DTO;

namespace ApprovalService.Application.Validators;

public class UpdateApprovalPolicyValidator : AbstractValidator<UpdateApprovalPolicyModel>
{
    public UpdateApprovalPolicyValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Policy Id is required.");

        RuleFor(x => x.Mode)
            .IsInEnum().WithMessage("Mode must be a valid ApprovalMode.");

        RuleFor(x => x.RequiredApprovals)
            .GreaterThan(0).WithMessage("RequiredApprovals must be greater than zero.");

        RuleFor(x => x.MaxLevel)
            .GreaterThanOrEqualTo(0).WithMessage("MaxLevel must be zero or positive.");
    }
}
