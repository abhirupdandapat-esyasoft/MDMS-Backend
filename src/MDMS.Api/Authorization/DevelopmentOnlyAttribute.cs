using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MDMS.Api.Authorization;

[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Method)]
public sealed class DevelopmentOnlyAttribute
    : Attribute, IResourceFilter
{
    public void OnResourceExecuting(
        ResourceExecutingContext context)
    {
        var environment = context.HttpContext
            .RequestServices
            .GetRequiredService<IWebHostEnvironment>();

        var address = context.HttpContext
            .Connection.RemoteIpAddress;

        if (address?.IsIPv4MappedToIPv6 == true)
        {
            address = address.MapToIPv4();
        }

        if (!environment.IsDevelopment()
            || address is null
            || !IPAddress.IsLoopback(address))
        {
            context.Result = new NotFoundResult();
        }
    }

    public void OnResourceExecuted(
        ResourceExecutedContext context)
    {
    }
}