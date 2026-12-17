using Clinic.Application.Security.Authentication;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class PersonFullNameComposerTests
{
    [Theory]
    [InlineData("John", null, "Doe", "John Doe")]
    [InlineData("John", "Michael", "Doe", "John Michael Doe")]
    [InlineData("John", " ", "Doe", "John Doe")]
    [InlineData(null, null, "Doe", "Doe")]
    [InlineData(null, null, null, "")]
    public void Compose_JoinsAvailableNameParts(
        string? firstName,
        string? fatherName,
        string? lastName,
        string expected)
    {
        Assert.Equal(expected, PersonFullNameComposer.Compose(firstName, fatherName, lastName));
    }
}
