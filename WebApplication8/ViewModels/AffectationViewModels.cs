using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication8.Models;

namespace WebApplication8.ViewModels;

public class AffectationFormViewModel
{
    [Required(ErrorMessage = "Veuillez sélectionner une session.")]
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner une session valide.")]
    [Display(Name = "Session")]
    public int SessionId { get; set; }

    [Required(ErrorMessage = "Veuillez sélectionner un intervenant.")]
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner un intervenant valide.")]
    [Display(Name = "Intervenant")]
    public int IntervenantId { get; set; }
}

public class AffectationsIndexViewModel
{
    public int? ConferenceId { get; set; }
    public int? SessionId { get; set; }

    public AffectationFormViewModel Formulaire { get; set; } = new();

    public List<SelectListItem> ConferencesDisponibles { get; set; } = new();
    public List<SelectListItem> SessionsDisponibles { get; set; } = new();
    public List<SelectListItem> IntervenantsDisponibles { get; set; } = new();
    public List<Session> Sessions { get; set; } = new();
}

public class MesSessionsViewModel
{
    public Intervenant? Intervenant { get; set; }
    public int? ConferenceId { get; set; }
    public List<SelectListItem> ConferencesDisponibles { get; set; } = new();
    public List<Session> Sessions { get; set; } = new();
}
