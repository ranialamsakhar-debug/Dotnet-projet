using Microsoft.AspNetCore.Mvc;
using WebApplication8.Models; // Assurez-vous d'avoir le bon namespace

namespace WebApplication8.Controllers
{
    public class HomeController : Controller
    {
        private readonly ConferencesContext _context;

        // ASP.NET Core injecte automatiquement votre base de données ici
        public HomeController(ConferencesContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            // On récupère toutes les conférences de la base
            var conferences = _context.Conferences.ToList();

            // On envoie les données à la vue
            return View(conferences);
        }
    }
}