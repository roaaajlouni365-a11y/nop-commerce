using Microsoft.AspNetCore.Mvc;

namespace Nop.Web.Controllers;

public class TickOffersController : BasePublicController
{
    [HttpGet("tick-offers")]
    public IActionResult Index() => View();
}