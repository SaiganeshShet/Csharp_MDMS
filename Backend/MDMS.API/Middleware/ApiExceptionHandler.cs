using MDMS.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger):IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context,Exception exception,CancellationToken ct)
    {
        var(status,title,detail)=exception switch
        {
            FluentValidation.ValidationException e=>(400,"Validation failed",string.Join("; ",e.Errors.Select(x=>x.ErrorMessage))),
            MDMS.Application.Exceptions.ValidationException e=>(400,"Bad Request",e.Message),
            ForbiddenException e=>(403,"Forbidden",e.Message),
            NotFoundException e=>(404,"Not Found",e.Message),
            ConflictException e=>(409,"Conflict",e.Message),
            _=>(500,"Internal Server Error","An unexpected error occurred.")
        };
        if(status==500)logger.LogError(exception,"Unhandled exception for {Method} {Path}.",context.Request.Method,context.Request.Path);
        context.Response.StatusCode=status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails{Status=status,Title=title,Detail=detail,Instance=context.Request.Path},ct);
        return true;
    }
}
