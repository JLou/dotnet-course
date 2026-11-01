using FluentValidation.TestHelper;
using MyApp.Contracts;

namespace MyApp.Contracts.Tests;

public class CreateTodoValidatorTests
{
    private readonly CreateTodoValidator validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Title_vide_est_refuse(string? title)
    {
        var result = validator.TestValidate(new CreateTodoRequest { Title = title! });

        result.ShouldHaveValidationErrorFor(request => request.Title)
            .WithErrorMessage("Le titre est obligatoire.")
            .Only();
    }

    [Fact]
    public void Title_de_100_caracteres_est_accepte()
    {
        var result = validator.TestValidate(new CreateTodoRequest { Title = new string('a', 100) });

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Title_de_101_caracteres_est_refuse()
    {
        var result = validator.TestValidate(new CreateTodoRequest { Title = new string('a', 101) });

        result.ShouldHaveValidationErrorFor(request => request.Title)
            .WithErrorMessage("Le titre est limité à 100 caractères.");
    }
}
