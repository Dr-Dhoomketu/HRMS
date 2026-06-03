using Microsoft.AspNetCore.Mvc;

namespace HRMS2.Controllers
{
    public class ModulesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
