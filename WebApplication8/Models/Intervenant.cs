using System;
using System.Collections.Generic;

namespace WebApplication8.Models;

public partial class Intervenant
{
    public int Id { get; set; }

    public string Nom { get; set; } = null!;

    public string Prenom { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Biographie { get; set; } = null!;

    public string Etablissement { get; set; } = null!;

    public string? UserId { get; set; }

    public virtual AspNetUser? User { get; set; }

    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();
}
