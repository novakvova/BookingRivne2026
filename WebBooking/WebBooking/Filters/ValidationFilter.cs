using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebBooking.Filters;

/// <summary>
/// Перед виконанням action шукає FluentValidation-валідатор для кожного аргументу
/// і повертає 400 у форматі { status, isValid, errors: { поле: [повідомлення] } }.
/// </summary>
public class ValidationFilter : IAsyncActionFilter
{
    private static string ToCamelCase(string str)
    {
        if (string.IsNullOrEmpty(str) || str.Length < 2) return str;
        return char.ToLowerInvariant(str[0]) + str.Substring(1);
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator)
                continue;

            var validationContext = new ValidationContext<object>(argument);
            var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);
            if (result.IsValid)
                continue;

            var errors = result.Errors
                .GroupBy(e => ToCamelCase(e.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            context.Result = new BadRequestObjectResult(new
            {
                status = 400,
                isValid = false,
                errors
            });
            return;
        }

        await next();
    }
}
