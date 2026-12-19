using Leitstelle.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace Leitstelle.Web.ErrorHandling;

public class ErrorHandler(ILogger<ErrorHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception error, CancellationToken stop)
    {
        var code = 500;
        var message = "Something went wrong.";

        if (error is RuleException)
        {
            code = 409;
            message = error.Message;
        }
        else if (error is DbUpdateConcurrencyException)
        {
            code = 409;
            message = "Someone else was faster. Please try again.";
        }
        else if (error is KeyNotFoundException)
        {
            code = 404;
            message = error.Message;
        }

        if (code == 500) logger.LogError(error, "Unexpected error.");
        else logger.LogInformation("Request refused with {Code}: {Message}", code, message);

        await Results.Problem(message, statusCode: code).ExecuteAsync(context);
        return true;
    }
}
