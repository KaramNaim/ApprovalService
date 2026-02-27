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
        DecidedByUserId = "checker-1",
        DecidedByRole = "Approver",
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

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void DecidedByUserId_WhenEmpty_FailsValidation(string userId)
    {
        var model = CreateValidModel();
        model.DecidedByUserId = userId;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.DecidedByUserId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void DecidedByRole_WhenEmpty_FailsValidation(string role)
    {
        var model = CreateValidModel();
        model.DecidedByRole = role;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.DecidedByRole);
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
