using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class Markalar
{
    public int MarkaId { get; set; }

    public string Ad { get; set; } = null!;

    public virtual ICollection<Urunler> Urunlers { get; set; } = new List<Urunler>();
}
