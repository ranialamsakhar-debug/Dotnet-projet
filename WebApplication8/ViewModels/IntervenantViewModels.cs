using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication8.Models;

namespace WebApplication8.ViewModels;

public class IntervenantFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le nom ne peut pas dépasser 50 caractères.")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le prénom ne peut pas dépasser 50 caractères.")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Veuillez saisir une adresse e-mail valide.")]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'établissement est obligatoire.")]
    [Display(Name = "Établissement")]
    public string Etablissement { get; set; } = string.Empty;

    [Required(ErrorMessage = "La biographie est obligatoire.")]
    [Display(Name = "Biographie")]
    public string Biographie { get; set; } = string.Empty;

    [Display(Name = "Compte utilisateur lié (optionnel)")]
    public string? UserId { get; set; }

    public List<SelectListItem> UtilisateursDisponibles { get; set; } = new();
}

public class IntervenantIndexViewModel
{
    public string? RechercheNom { get; set; }
    public string? RechercheEtablissement { get; set; }
    public List<Intervenant> Intervenants { get; set; } = new();
}

public class MonProfilIntervenantViewModel
{
    public int Id { get; set; }

    public bool ProfilExiste { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le nom ne peut pas dépasser 50 caractères.")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le prénom ne peut pas dépasser 50 caractères.")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Veuillez saisir une adresse e-mail valide.")]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'établissement est obligatoire.")]
    [Display(Name = "Établissement")]
    public string Etablissement { get; set; } = string.Empty;

    [Required(ErrorMessage = "La biographie est obligatoire.")]
    [Display(Name = "Biographie")]
    public string Biographie { get; set; } = string.Empty;

    public List<Session> Sessions { get; set; } = new();
}
