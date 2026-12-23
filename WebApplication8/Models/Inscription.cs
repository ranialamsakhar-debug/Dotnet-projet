using System;
using System.Collections.Generic;

namespace WebApplication8.Models;

public partial class Inscription
{
    public int Id { get; set; }

    public DateTime DateInscription { get; set; }

    public int Statut { get; set; }

    public bool EstPresent { get; set; }

    public int ConferenceId { get; set; }

    public string UserId { get; set; } = null!;

    public virtual Attestation? Attestation { get; set; }

    public virtual Conference Conference { get; set; } = null!;

    public virtual AspNetUser User { get; set; } = null!;
}
