using System.Reflection;
using MDMS.API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Tests.Security;

public sealed class ControllerAuthorizationTests
{
    [Fact]
    public void AllNonAuthControllers_MustRequireAuthorization()
    {
        var controllerTypes = typeof(AuthController).Assembly
            .GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();

        Assert.NotEmpty(controllerTypes);

        foreach (var controller in controllerTypes)
        {
            if (controller == typeof(AuthController))
            {
                Assert.NotNull(controller.GetCustomAttribute<AllowAnonymousAttribute>());
                continue;
            }

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
