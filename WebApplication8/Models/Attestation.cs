using System;
using System.Collections.Generic;

namespace WebApplication8.Models;

public partial class Attestation
{
    public int Id { get; set; }

    public string Numero { get; set; } = null!;

    public DateTime DateGeneration { get; set; }

    public int InscriptionId { get; set; }

    public virtual Inscription Inscription { get; set; } = null!;
}
