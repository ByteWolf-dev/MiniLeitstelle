using Leitstelle.Core.Dtos;
using Leitstelle.Domain.Enums;
using Leitstelle.Web.Validators;

namespace Leitstelle.Tests.Web;

public class ShiftInputValidatorTests
{
    private readonly ShiftInputValidator validator = new();
    private readonly ShiftInput good = new(new(2026, 12, 21), new(7, 0), new(19, 0), ShiftType.RTW, "1", "ANNA", "BENE", null, null);

    [Fact]
    public void Good_input_is_fine()
    {
        Assert.Empty(Errors(good));
        Assert.Empty(Errors(good with { Start = new(18, 0), End = new(8, 0) }));
        Assert.Empty(Errors(good with { Type = ShiftType.LS, Car = null, Medic = null }));
    }

    [Fact]
    public void Wrong_input_gets_a_reason()
    {
        Assert.Equal(["Please choose a date."], Errors(good with { Date = default }));
        Assert.Equal(["Start and end must be different."], Errors(good with { End = good.Start }));
        Assert.Equal(["Please choose a type."], Errors(good with { Type = (ShiftType)99 }));
        Assert.Equal(["Please enter a driver."], Errors(good with { Driver = " " }));
        Assert.Equal(["A name can have at most 20 characters."], Errors(good with { Medic = new string('a', 21) }));
        Assert.Equal(["The car can have at most 10 characters."], Errors(good with { Car = new string('1', 11) }));
    }

    private List<string> Errors(ShiftInput input) => validator.Validate(input).Errors.Select(e => e.ErrorMessage).ToList();
}
