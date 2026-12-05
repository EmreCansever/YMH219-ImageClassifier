namespace ImageClassifier.Models
{
    /// <summary>Bir sınıfın olasılığı.</summary>
    public record SinifSkoru(string Sinif, float Olasilik);

    /// <summary>
    /// Bir görüntü için tahmin sonucu: tahmin edilen kategori, güven skoru ve tüm sınıfların olasılıkları.
    /// </summary>
    public class TahminSonucu
    {
        public TahminSonucu(string dosyaYolu, IReadOnlyList<SinifSkoru> skorlar)
        {
            DosyaYolu = dosyaYolu;
            Skorlar = skorlar.OrderByDescending(s => s.Olasilik).ToList();
            TahminEdilen = Skorlar.Count > 0 ? Skorlar[0].Sinif : "?";
            Guven = Skorlar.Count > 0 ? Skorlar[0].Olasilik : 0f;
        }

        public string DosyaYolu { get; }
        public string DosyaAdi => Path.GetFileName(DosyaYolu);
        public string TahminEdilen { get; }
        public float Guven { get; }
        public IReadOnlyList<SinifSkoru> Skorlar { get; }

        /// <summary>Toplu tahminde görüntünün bulunduğu klasörün adı (bilinen gerçek etiket), yoksa null.</summary>
        public string? GercekEtiket { get; init; }

        public bool? DogruMu => GercekEtiket == null ? null : string.Equals(GercekEtiket, TahminEdilen, StringComparison.OrdinalIgnoreCase);
    }
}
