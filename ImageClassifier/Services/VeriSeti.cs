using ImageClassifier.Models;

namespace ImageClassifier.Services
{
    /// <summary>
    /// Klasör yapısından etiketli görüntü listesi oluşturur.
    /// Beklenen yapı: &lt;klasör&gt;/&lt;kategori adı&gt;/*.jpg|png|bmp — alt klasör adı etiket olarak kullanılır.
    /// </summary>
    public static class VeriSeti
    {
        public static readonly string[] DesteklenenUzantilar = { ".jpg", ".jpeg", ".png", ".bmp" };

        public static bool GoruntuDosyasiMi(string yol) =>
            DesteklenenUzantilar.Contains(Path.GetExtension(yol).ToLowerInvariant());

        public static List<GoruntuGirdisi> KlasordenOku(string klasor)
        {
            if (!Directory.Exists(klasor))
                throw new DirectoryNotFoundException($"Veri seti klasörü bulunamadı: {klasor}");

            var liste = new List<GoruntuGirdisi>();
            foreach (string kategoriKlasoru in Directory.GetDirectories(klasor).OrderBy(k => k, StringComparer.OrdinalIgnoreCase))
            {
                string etiket = Path.GetFileName(kategoriKlasoru);
                foreach (string dosya in Directory.GetFiles(kategoriKlasoru).Where(GoruntuDosyasiMi).OrderBy(d => d))
                    liste.Add(new GoruntuGirdisi { ImagePath = Path.GetFullPath(dosya), Label = etiket });
            }
            return liste;
        }

        /// <summary>Eğitime uygun olup olmadığını kontrol eder; değilse açıklayıcı bir hata fırlatır.</summary>
        public static void EgitimIcinDogrula(IReadOnlyCollection<GoruntuGirdisi> veri, string klasor)
        {
            var gruplar = veri.GroupBy(v => v.Label).ToList();
            if (gruplar.Count < 2)
                throw new InvalidOperationException(
                    $"\"{klasor}\" içinde en az iki kategori klasörü (her birinde görüntüler) olmalıdır. Bulunan kategori sayısı: {gruplar.Count}.");

            var azOlan = gruplar.Where(g => g.Count() < 5).Select(g => g.Key).ToList();
            if (azOlan.Count > 0)
                throw new InvalidOperationException(
                    "Her kategoride en az 5 görüntü olmalıdır. Yetersiz kategoriler: " + string.Join(", ", azOlan));
        }

        /// <summary>
        /// Uygulamanın çalıştığı klasörden yukarı doğru çıkarak depodaki "veri-seti" klasörünü arar.
        /// </summary>
        public static string? VarsayilanKlasoruBul()
        {
            DirectoryInfo? dizin = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 8 && dizin != null; i++, dizin = dizin.Parent)
            {
                string aday = Path.Combine(dizin.FullName, "veri-seti");
                if (Directory.Exists(Path.Combine(aday, "egitim")))
                    return aday;
            }
            return null;
        }
    }
}
