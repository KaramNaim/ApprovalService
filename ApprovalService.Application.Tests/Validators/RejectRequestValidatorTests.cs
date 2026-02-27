using FluentAssertions;
using FluentValidation.TestHelper;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Validators;

namespace ApprovalService.Application.Tests.Validators;

public class RejectRequestValidatorTests
{
    private readonly RejectRequestValidator _validator = new();

    private static RejectRequestModel CreateValidModel() => new()
    {
        ApprovalRequestId = Guid.NewGuid(),
        DecidedByUserId = "checker-1",
        DecidedByRole = "Approver",
        Level = 1,
        Reason = "Not authorized for this amount"
    };

    [Fact]
    public void ValidModel_PassesValidation()
    {
        var result = _validator.TestValidate(CreateValidModel());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Reason_WhenEmpty_FailsValidation(string reason)
    {
        var model = CreateValidModel();
        model.Reason = reason;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Reason);
    }

    [Fact]
    public void ApprovalRequestId_WhenEmpty_FailsValidation()
    {
        var model = CreateValidModel();
        model.ApprovalRequestId = Guid.Empty;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.ApprovalRequestId);
    }
}
