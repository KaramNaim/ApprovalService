using FluentValidation;
using ApprovalService.Application.DTO;
using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.Validators;

public class CreateApprovalPolicyValidator : AbstractValidator<CreateApprovalPolicyModel>
{
    public CreateApprovalPolicyValidator()
    {
        RuleFor(x => x.EntityType)
            .IsInEnum().WithMessage("EntityType must be a valid ApprovalEntityType.");

        RuleFor(x => x.Mode)
            .IsInEnum().WithMessage("Mode must be a valid ApprovalMode.");

        RuleFor(x => x.RequiredApprovals)
            .GreaterThan(0).WithMessage("RequiredApprovals must be greater than zero.");

        RuleFor(x => x.MaxLevel)
            .GreaterThanOrEqualTo(0).WithMessage("MaxLevel must be zero or positive.");
    }
}
