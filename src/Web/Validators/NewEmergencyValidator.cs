using FluentValidation;
using Leitstelle.Domain.Models;
using Leitstelle.Web.Dtos;

namespace Leitstelle.Web.Validators;

public class NewEmergencyValidator : AbstractValidator<NewEmergency>
{
    public NewEmergencyValidator()
    {
        RuleFor(e => e.Description)
            .NotEmpty().WithMessage("Please describe what happened.")
            .MaximumLength(200).WithMessage("The description can have at most 200 characters.");

        RuleFor(e => e.Priority)
            .InclusiveBetween(1, 3).WithMessage("The priority must be 1, 2 or 3.");

        RuleFor(e => e.Lat)
            .InclusiveBetween(City.South, City.North).WithMessage("The latitude is outside of Linz.");

        RuleFor(e => e.Lng)
            .InclusiveBetween(City.West, City.East).WithMessage("The longitude is outside of Linz.");
    }
}
