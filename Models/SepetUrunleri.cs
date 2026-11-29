using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class SepetUrunleri
{
    public int SepetUrunId { get; set; }

    public int KullaniciId { get; set; }

    public int UrunId { get; set; }

    public int Adet { get; set; }

    public virtual Kullanicilar Kullanici { get; set; } = null!;

    public virtual Urunler Urun { get; set; } = null!;
}
