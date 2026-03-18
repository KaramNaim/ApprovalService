using FluentAssertions;
using FluentValidation.TestHelper;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Validators;

namespace ApprovalService.Application.Tests.Validators;

public class ApproveRequestValidatorTests
{
    private readonly ApproveRequestValidator _validator = new();

    private static ApproveRequestModel CreateValidModel() => new()
    {
        ApprovalRequestId = Guid.NewGuid(),
        Level = 1
    };

    [Fact]
    public void ValidModel_PassesValidation()
    {
        var result = _validator.TestValidate(CreateValidModel());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ApprovalRequestId_WhenEmpty_FailsValidation()
    {
        var model = CreateValidModel();
        model.ApprovalRequestId = Guid.Empty;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.ApprovalRequestId);
    }

    [Fact]
    public void Level_WhenNegative_FailsValidation()
    {
        var model = CreateValidModel();
        model.Level = -1;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Level);
    }

    [Fact]
    public void Level_WhenZero_PassesValidation()
    {
        var model = CreateValidModel();
        model.Level = 0;
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(x => x.Level);
    }
}
