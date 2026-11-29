using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class SiparisDetaylari
{
    public int SiparisDetayId { get; set; }

    public int SiparisId { get; set; }

    public int UrunId { get; set; }

    public int Adet { get; set; }

    public decimal BirimFiyat { get; set; }

    public string Durum { get; set; } = null!;

    public virtual Siparisler Siparis { get; set; } = null!;

    public virtual Urunler Urun { get; set; } = null!;
}
