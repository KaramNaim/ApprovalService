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

        RuleFor(x => x.MinAmount)
            .GreaterThanOrEqualTo(0).When(x => x.MinAmount.HasValue)
            .WithMessage("MinAmount must be zero or positive.");

        RuleFor(x => x.MaxAmount)
            .GreaterThan(0).When(x => x.MaxAmount.HasValue)
            .WithMessage("MaxAmount must be greater than zero.");

        RuleFor(x => x)
            .Must(x => !x.MinAmount.HasValue || !x.MaxAmount.HasValue || x.MinAmount < x.MaxAmount)
            .WithMessage("MinAmount must be less than MaxAmount.");

        RuleForEach(x => x.RoutingRules).ChildRules(rule =>
        {
            rule.RuleFor(r => r.AllowedRole).NotEmpty().MaximumLength(128);
            rule.RuleFor(r => r.ApprovalLevel).GreaterThanOrEqualTo(1)
                .WithMessage("ApprovalLevel must be at least 1.");
        });

        RuleFor(x => x)
            .Must(x =>
            {
                if (x.Mode != ApprovalMode.Hierarchy || x.RoutingRules.Count == 0) return true;
                var definedLevels = x.RoutingRules.Select(r => r.ApprovalLevel).Distinct().ToHashSet();
                return Enumerable.Range(1, x.MaxLevel).All(definedLevels.Contains);
            })
            .WithMessage("Hierarchy mode requires routing rules for every level from 1 to MaxLevel.");

        RuleFor(x => x)
            .Must(x =>
            {
                if (x.Mode == ApprovalMode.Hierarchy || x.RoutingRules.Count == 0) return true;
                return x.RoutingRules.All(r => r.ApprovalLevel == 1);
            })
            .WithMessage("Single/Multi mode routing rules must all be at level 1.");
    }
}
