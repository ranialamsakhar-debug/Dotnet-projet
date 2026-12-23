using System.ComponentModel.DataAnnotations;

namespace WebApplication8.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "L'adresse e-mail ou le nom d'utilisateur est obligatoire.")]
    [Display(Name = "E-mail ou nom d'utilisateur")]
    public string Identifiant { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [Display(Name = "Se souvenir de moi")]
    public bool SeSouvenirDeMoi { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le prénom ne peut pas dépasser 50 caractères.")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le nom ne peut pas dépasser 50 caractères.")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Veuillez saisir une adresse e-mail valide.")]
    [StringLength(256, ErrorMessage = "L'adresse e-mail ne peut pas dépasser 256 caractères.")]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [Required(ErrorMessage = "La confirmation du mot de passe est obligatoire.")]
    [DataType(DataType.Password)]
    [Compare(nameof(MotDePasse), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le mot de passe")]
    public string ConfirmationMotDePasse { get; set; } = string.Empty;

    [Required(ErrorMessage = "Veuillez choisir un type de compte.")]
    [Display(Name = "Type de compte")]
    public string Role { get; set; } = "Participant";
}

public class UtilisateurRoleItemViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string NomComplet { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> RolesActuels { get; set; } = new();
}

public class GestionRolesViewModel
{
    public List<UtilisateurRoleItemViewModel> Utilisateurs { get; set; } = new();
    public List<string> TousLesRoles { get; set; } = new() { "Admin", "Participant", "Intervenant" };
}
