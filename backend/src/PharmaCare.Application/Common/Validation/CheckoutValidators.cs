using FluentValidation;
using PharmaCare.Application.Features.Carts;
using PharmaCare.Application.Features.Coupons;
using PharmaCare.Application.Features.HealthTools;
using PharmaCare.Application.Features.Identity;
using PharmaCare.Application.Features.Orders;
using PharmaCare.Application.Features.Support;

namespace PharmaCare.Application.Common.Validation;

public sealed class AddressDtoValidator : AbstractValidator<AddressDto>
{
    public AddressDtoValidator()
    {
        RuleFor(address => address.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(address => address.LastName).NotEmpty().MaximumLength(100);
        RuleFor(address => address.Street).NotEmpty().MaximumLength(250);
        RuleFor(address => address.City).NotEmpty().MaximumLength(100);
        RuleFor(address => address.Country).NotEmpty().MaximumLength(100);
        RuleFor(address => address.PostalCode).MaximumLength(20);
        RuleFor(address => address.Email).NotEmpty().EmailAddress();
        RuleFor(address => address.Phone).NotEmpty().MaximumLength(30);
    }
}

public sealed class CheckoutRequestValidator : AbstractValidator<CheckoutRequest>
{
    public CheckoutRequestValidator()
    {
        RuleFor(request => request.ShippingAddress).NotNull().SetValidator(new AddressDtoValidator());
        RuleFor(request => request.BillingAddress!)
            .SetValidator(new AddressDtoValidator())
            .When(request => request.BillingAddress is not null);
        RuleFor(request => request.CouponCode).MaximumLength(50);
        RuleFor(request => request.Notes).MaximumLength(2000);
    }
}

public sealed class AddCartItemRequestValidator : AbstractValidator<AddCartItemRequest>
{
    public AddCartItemRequestValidator()
    {
        RuleFor(request => request.ProductId).NotEmpty();
        RuleFor(request => request.Quantity).InclusiveBetween(1, 100);
    }
}

public sealed class UpdateCartItemRequestValidator : AbstractValidator<UpdateCartItemRequest>
{
    public UpdateCartItemRequestValidator() =>
        RuleFor(request => request.Quantity).InclusiveBetween(0, 100);
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(request => request.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.LastName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Email).NotEmpty().EmailAddress();
        RuleFor(request => request.PhoneNumber).MaximumLength(30);
        RuleFor(request => request.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress();
        RuleFor(request => request.Password).NotEmpty();
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(request => request.CurrentPassword).NotEmpty();
        RuleFor(request => request.NewPassword).NotEmpty().MinimumLength(8);
    }
}

public sealed class CreateContactMessageRequestValidator : AbstractValidator<CreateContactMessageRequest>
{
    public CreateContactMessageRequestValidator()
    {
        RuleFor(request => request.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.LastName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Email).NotEmpty().EmailAddress();
        RuleFor(request => request.Subject).NotEmpty().MaximumLength(200);
        RuleFor(request => request.Message).NotEmpty().MaximumLength(4000);
    }
}

public sealed class UpsertCouponRequestValidator : AbstractValidator<UpsertCouponRequest>
{
    public UpsertCouponRequestValidator()
    {
        RuleFor(request => request.Code).NotEmpty().MaximumLength(50);
        RuleFor(request => request.Value).GreaterThan(0);
        RuleFor(request => request.Value)
            .LessThanOrEqualTo(100)
            .When(request => request.DiscountType == Domain.Enums.DiscountType.Percentage)
            .WithMessage("A percentage discount cannot exceed 100.");
        RuleFor(request => request.MinimumOrderAmount).GreaterThanOrEqualTo(0);
        RuleFor(request => request.MaxRedemptions).GreaterThan(0).When(request => request.MaxRedemptions.HasValue);
    }
}

public sealed class BmiRequestValidator : AbstractValidator<BmiRequest>
{
    public BmiRequestValidator()
    {
        RuleFor(request => request.Age).InclusiveBetween(1, 120);
        RuleFor(request => request.HeightCm).InclusiveBetween(50m, 260m);
        RuleFor(request => request.WeightKg).InclusiveBetween(2m, 500m);
    }
}
