using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace NurBlog.Api.Services;

/// <summary>Kullanıcının düzeltebileceği bir hata. Mesajı ekranda gösterilir.</summary>
public class UserInputException(string message) : Exception(message);

/// <summary>Bu hataları her controller için 400 yanıtına çevirir.</summary>
public class UserInputExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not UserInputException e) return;
        context.Result = new BadRequestObjectResult(new { message = e.Message });
        context.ExceptionHandled = true;
    }
}