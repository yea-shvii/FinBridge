using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinBridge.Controllers;

[Authorize]
public class RoleCheckController : Controller
{
    [Authorize(Roles = "Customer")]
    public IActionResult Customer()
    {
        return Content("Customer access verified!");
    }

    [Authorize(Roles = "Agent")]
    public IActionResult Agent()
    {
        return Content("Agent access verified!");
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Admin()
    {
        return Content("Admin access verified!");
    }
}