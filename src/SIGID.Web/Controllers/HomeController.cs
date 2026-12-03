using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SIGID.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    // Corrección 01: el Dashboard es la única página principal. La ruta anterior de Inicio redirige allí.
    public IActionResult Index() => RedirectToAction("Index", "Dashboard");

    // La página de error debe poder mostrarse aunque no haya sesión.
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }
}
