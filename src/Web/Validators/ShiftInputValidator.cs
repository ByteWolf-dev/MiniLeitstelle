using FluentValidation;
using Leitstelle.Core.Dtos;

namespace Leitstelle.Web.Validators;

public class ShiftInputValidator : AbstractValidator<ShiftInput>
{
    private const string NameTooLong = "A name can have at most 20 characters.";

    public ShiftInputValidator()
    {
        RuleFor(s => s.Date).NotEmpty().WithMessage("Please choose a date.");
        RuleFor(s => s.End).NotEqual(s => s.Start).WithMessage("Start and end must be different.");
        RuleFor(s => s.Type).IsInEnum().WithMessage("Please choose a type.");
        RuleFor(s => s.Car).MaximumLength(10).WithMessage("The car can have at most 10 characters.");

        RuleFor(s => s.Driver)
            .NotEmpty().WithMessage("Please enter a driver.")
            .MaximumLength(20).WithMessage(NameTooLong);
        RuleFor(s => s.Medic).MaximumLength(20).WithMessage(NameTooLong);
        RuleFor(s => s.Third).MaximumLength(20).WithMessage(NameTooLong);
        RuleFor(s => s.Fourth).MaximumLength(20).WithMessage(NameTooLong);
    }
}
