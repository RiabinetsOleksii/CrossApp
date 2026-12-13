using CrossApp.Contracts;
using FluentValidation;

namespace Api.Contracts;

public sealed class SaveSensorRequestValidator : AbstractValidator<SaveSensorRequest>
{
    public SaveSensorRequestValidator()
    {
        RuleFor(x => x.ControllerId)
            .NotEmpty().WithMessage("Контролер обов'язковий.")
            .MaximumLength(80).WithMessage("Ідентифікатор контролера: максимум 80 символів.");

        RuleFor(x => x.Model)
            .NotEmpty().WithMessage("Модель обов'язкова.")
            .MaximumLength(100).WithMessage("Модель: максимум 100 символів.");

        RuleFor(x => x.PingIntervalMs)
            .GreaterThan(0).WithMessage("Інтервал має бути додатним.")
            .LessThanOrEqualTo(86_400_000).WithMessage("Інтервал не може перевищувати добу.");

        RuleFor(x => x.Location)
            .MaximumLength(200).WithMessage("Локація: максимум 200 символів.");

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Невідомий статус сенсора.");

        RuleFor(x => x.Location)
            .NotEmpty().WithMessage("Для активного, ремонтного або зламаного сенсора потрібна локація.")
            .When(x => x.Status != SensorState.New);
    }
}
