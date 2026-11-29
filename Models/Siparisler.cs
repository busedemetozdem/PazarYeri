using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class Siparisler
{
    public int SiparisId { get; set; }

    public int KullaniciId { get; set; }

    public int AdresId { get; set; }

    public DateTime SiparisTarihi { get; set; }

    public decimal ToplamTutar { get; set; }

    public virtual Adresler Adres { get; set; } = null!;

    public virtual Kullanicilar Kullanici { get; set; } = null!;

    public virtual ICollection<SiparisDetaylari> SiparisDetaylaris { get; set; } = new List<SiparisDetaylari>();
}
