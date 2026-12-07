using Microsoft.AspNetCore.Mvc;

namespace WebApplicationDotnetReact.Controllers
{
    public class RemindersController : Controller
    {
        public IActionResult Index()
        {

            return View();
        }
    }
}
