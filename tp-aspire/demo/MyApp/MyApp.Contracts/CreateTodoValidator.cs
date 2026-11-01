using FluentValidation;

namespace MyApp.Contracts;

public sealed class CreateTodoValidator : AbstractValidator<CreateTodoRequest>
{
    public CreateTodoValidator()
    {
        RuleFor(request => request.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Le titre est obligatoire.")
            .MaximumLength(100).WithMessage("Le titre est limité à 100 caractères.");
    }
}
