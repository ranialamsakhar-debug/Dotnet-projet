using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication8.Models;

namespace WebApplication8.ViewModels;

public class ProgrammeSessionItemViewModel
{
    public int Id { get; set; }
    public string Titre { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Debut { get; set; }
    public DateTime Fin { get; set; }
    public string SalleNom { get; set; } = string.Empty;
    public string SalleEmplacement { get; set; } = string.Empty;
    public List<string> Intervenants { get; set; } = new();
}

public class ProgrammeJourViewModel
{
    public DateTime Jour { get; set; }

    public string LibelleJour
    {
        get
        {
            var culture = CultureInfo.GetCultureInfo("fr-FR");
            var texte = Jour.ToString("dddd dd MMMM yyyy", culture);
            return string.IsNullOrEmpty(texte)
                ? texte
                : char.ToUpper(texte[0], culture) + texte[1..];
        }
    }

    public List<ProgrammeSessionItemViewModel> Sessions { get; set; } = new();
}

public class ProgrammeConferenceViewModel
{
    public Conference? Conference { get; set; }
    public List<Conference> ConferencesDisponibles { get; set; } = new();

    public DateTime? Jour { get; set; }
    public int? SalleId { get; set; }
    public int? IntervenantId { get; set; }

    public List<SelectListItem> JoursDisponibles { get; set; } = new();
    public List<SelectListItem> SallesDisponibles { get; set; } = new();
    public List<SelectListItem> IntervenantsDisponibles { get; set; } = new();

    public List<ProgrammeJourViewModel> Jours { get; set; } = new();
}
