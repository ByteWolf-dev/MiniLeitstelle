using Leitstelle.Domain.Models;
using Leitstelle.Web.Dtos;
using Leitstelle.Web.Validators;

namespace Leitstelle.Tests.Web;

public class NewEmergencyValidatorTests
{
    private readonly NewEmergencyValidator validator = new();
    private readonly NewEmergency good = new("Chest pain", 1, 48.30, 14.28);

    [Fact]
    public void Good_input_is_fine() => Assert.Empty(Errors(good));

    [Fact]
    public void Description_must_not_be_empty_or_too_long()
    {
        Assert.Equal(["Please describe what happened."], Errors(good with { Description = "" }));
        Assert.Equal(["Please describe what happened."], Errors(good with { Description = "   " }));
        Assert.Empty(Errors(good with { Description = new string('a', 200) }));
        Assert.Equal(["The description can have at most 200 characters."], Errors(good with { Description = new string('a', 201) }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Priority_must_be_1_2_or_3(int priority)
    {
        Assert.Equal(["The priority must be 1, 2 or 3."], Errors(good with { Priority = priority }));
    }

    [Fact]
    public void Place_must_be_in_the_city()
    {
        Assert.Empty(Errors(good with { Lat = City.South, Lng = City.West }));
        Assert.Equal(["The latitude is outside of Linz."], Errors(good with { Lat = City.South - 0.01 }));
        Assert.Equal(["The longitude is outside of Linz."], Errors(good with { Lng = 16.37 }));
    }

    private List<string> Errors(NewEmergency input) => validator.Validate(input).Errors.Select(e => e.ErrorMessage).ToList();
}
