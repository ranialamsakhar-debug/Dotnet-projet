using System;
using System.Collections.Generic;

namespace WebApplication8.Models;

public partial class Salle
{
    public int Id { get; set; }

    public string Nom { get; set; } = null!;

    public int Capacite { get; set; }

    public string Emplacement { get; set; } = null!;

    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();
}
