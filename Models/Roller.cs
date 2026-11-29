using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class Roller
{
    public int RolId { get; set; }

    public string Ad { get; set; } = null!;

    public virtual ICollection<Kullanicilar> Kullanicilars { get; set; } = new List<Kullanicilar>();
}
