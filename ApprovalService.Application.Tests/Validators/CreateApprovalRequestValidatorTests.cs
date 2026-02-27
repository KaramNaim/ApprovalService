using FluentAssertions;
using FluentValidation.TestHelper;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Validators;
using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.Tests.Validators;

public class CreateApprovalRequestValidatorTests
{
    private readonly CreateApprovalRequestValidator _validator = new();

    private static CreateApprovalRequestModel CreateValidModel() => new()
    {
        EntityType = ApprovalEntityType.BulkPayout,
        EntityId = "entity-123",
        RequestedByUserId = "user-1",
        RequestedByRole = "Maker",
        CorrelationId = Guid.NewGuid().ToString(),
        Amount = 1000m,
        Currency = "USD"
    };

    [Fact]
    public void ValidModel_PassesValidation()
    {
        var model = CreateValidModel();
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void EntityId_WhenEmptyOrNull_FailsValidation(string entityId)
    {
        var model = CreateValidModel();
        model.EntityId = entityId;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.EntityId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void RequestedByUserId_WhenEmpty_FailsValidation(string userId)
    {
        var model = CreateValidModel();
        model.RequestedByUserId = userId;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.RequestedByUserId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void RequestedByRole_WhenEmpty_FailsValidation(string role)
    {
        var model = CreateValidModel();
        model.RequestedByRole = role;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.RequestedByRole);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CorrelationId_WhenEmpty_FailsValidation(string correlationId)
    {
        var model = CreateValidModel();
        model.CorrelationId = correlationId;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.CorrelationId);
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDD")]
    public void Currency_WhenAmountPresentAndNot3Chars_FailsValidation(string currency)
    {
        var model = CreateValidModel();
        model.Amount = 100m;
        model.Currency = currency;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Currency);
    }

    [Fact]
    public void Currency_WhenAmountNull_SkipsValidation()
    {
        var model = CreateValidModel();
        model.Amount = null;
        model.Currency = null;
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(x => x.Currency);
    }

    [Fact]
    public void Amount_WhenNegative_FailsValidation()
    {
        var model = CreateValidModel();
        model.Amount = -1m;
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Amount);
    }

    [Fact]
    public void Amount_WhenZero_PassesValidation()
    {
        var model = CreateValidModel();
        model.Amount = 0m;
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(x => x.Amount);
    }
}
