using MahamayaTraderERP.Application.Authentication.Commands.Register;
using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Application.Products.Commands.CreateProduct;
using FluentValidation.TestHelper;

namespace MahamayaTraderERP.Tests.Validation;

public class ValidatorTests
{
    private readonly CreateProductCommandValidator _productValidator = new();
    private readonly RegisterCommandValidator _registerValidator = new();

    [Fact]
    public void CreateProduct_MissingNameAndSku_HasErrors()
    {
        var command = new CreateProductCommand(
            Name: "", Sku: "", Description: null, UnitOfMeasure: "pcs",
            UnitPrice: 10, CostPrice: 5, StockQuantity: 1, ReorderLevel: 0,
            ProductCategoryId: Guid.NewGuid(), BrandId: null);

        var result = _productValidator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Name);
        result.ShouldHaveValidationErrorFor(x => x.Sku);
    }

    [Fact]
    public void CreateProduct_NegativePrice_HasError()
    {
        var command = new CreateProductCommand(
            Name: "Hammer", Sku: "HM-1", Description: null, UnitOfMeasure: "pcs",
            UnitPrice: -1, CostPrice: 5, StockQuantity: 1, ReorderLevel: 0,
            ProductCategoryId: Guid.NewGuid(), BrandId: null);

        _productValidator.TestValidate(command).ShouldHaveValidationErrorFor(x => x.UnitPrice);
    }

    [Fact]
    public void CreateProduct_Valid_PassesValidation()
    {
        var command = new CreateProductCommand(
            Name: "Hammer", Sku: "HM-1", Description: "Claw hammer", UnitOfMeasure: "pcs",
            UnitPrice: 10, CostPrice: 5, StockQuantity: 1, ReorderLevel: 0,
            ProductCategoryId: Guid.NewGuid(), BrandId: null);

        _productValidator.TestValidate(command).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Register_InvalidEmailAndWeakPassword_HasErrors()
    {
        var command = new RegisterCommand(new RegisterRequest("not-an-email", "weak", "A", "B"));

        var result = _registerValidator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Request.Email);
        result.ShouldHaveValidationErrorFor(x => x.Request.Password);
    }

    [Fact]
    public void Register_Valid_PassesValidation()
    {
        var command = new RegisterCommand(new RegisterRequest("user@test.com", "Password1!", "Jane", "Doe"));

        _registerValidator.TestValidate(command).ShouldNotHaveAnyValidationErrors();
    }
}
