using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication8.Models;

namespace WebApplication8.ViewModels;

public class SessionFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre de la session est obligatoire.")]
    [StringLength(150, ErrorMessage = "Le titre de la session ne peut pas dépasser 150 caractères.")]
    [Display(Name = "Titre")]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La description est obligatoire.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'heure de début est obligatoire.")]
    [Display(Name = "Début")]
    [DataType(DataType.DateTime)]
    public DateTime Debut { get; set; }

    [Required(ErrorMessage = "L'heure de fin est obligatoire.")]
    [Display(Name = "Fin")]
    [DataType(DataType.DateTime)]
    public DateTime Fin { get; set; }

    [Required(ErrorMessage = "Veuillez sélectionner une conférence.")]
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner une conférence valide.")]
    [Display(Name = "Conférence")]
    public int ConferenceId { get; set; }

    [Required(ErrorMessage = "Veuillez sélectionner une salle.")]
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner une salle valide.")]
    [Display(Name = "Salle")]
    public int SalleId { get; set; }

    [Display(Name = "Intervenants")]
    public List<int> IntervenantIds { get; set; } = new();

    public List<SelectListItem> ConferencesDisponibles { get; set; } = new();
    public List<SelectListItem> SallesDisponibles { get; set; } = new();
    public List<SelectListItem> IntervenantsDisponibles { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Fin <= Debut)
        {
            yield return new ValidationResult(
                "L'heure de fin doit être postérieure à l'heure de début.",
                new[] { nameof(Fin) });
        }
    }
}

public class SessionIndexViewModel
{
    public string? Recherche { get; set; }
    public int? ConferenceId { get; set; }
    public int? SalleId { get; set; }
    public DateTime? DateFiltre { get; set; }
    public List<SelectListItem> ConferencesDisponibles { get; set; } = new();
    public List<SelectListItem> SallesDisponibles { get; set; } = new();
    public List<Session> Sessions { get; set; } = new();
}
