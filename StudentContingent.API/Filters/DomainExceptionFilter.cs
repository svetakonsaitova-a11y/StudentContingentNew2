using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace StudentContingent.API.Filters;

// ошибки из репозиториев и модели -> понятный HTTP-ответ вместо 500
public class DomainExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var (status, title) = context.Exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Объект не найден"),
            InvalidOperationException => (StatusCodes.Status400BadRequest, "Операция недопустима"),
            DbUpdateException => (StatusCodes.Status409Conflict, "Конфликт данных"),
            _ => (0, string.Empty)
        };

        // остальные ошибки не трогаем
        if (status == 0)
        {
            return;
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = context.Exception switch
            {
                DbUpdateConcurrencyException => "Состояние изменилось другим запросом. Обновите карточку и повторите операцию.",
                DbUpdateException => "Не удалось сохранить данные. Проверьте уникальность значений и связанные записи.",
                _ => context.Exception.Message
            }
        };
        context.Result = new ObjectResult(problem) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
