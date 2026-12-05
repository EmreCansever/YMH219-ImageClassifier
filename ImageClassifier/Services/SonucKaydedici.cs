using System.Globalization;
using System.Text;
using ImageClassifier.Models;

namespace ImageClassifier.Services
{
    /// <summary>Tahmin sonuçlarını CSV (Excel'de açılabilir, ; ayraçlı) dosyasına yazar.</summary>
    public static class SonucKaydedici
    {
        public static void CsvKaydet(string yol, IReadOnlyList<TahminSonucu> sonuclar, IReadOnlyList<string> siniflar)
        {
            var kultur = CultureInfo.GetCultureInfo("tr-TR");
            using var yazici = new StreamWriter(yol, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            var baslik = new List<string> { "Dosya", "Tahmin", "Guven(%)", "GercekEtiket", "Dogru" };
            baslik.AddRange(siniflar.Select(s => $"P({s})"));
            yazici.WriteLine(string.Join(";", baslik));

            foreach (TahminSonucu s in sonuclar)
            {
                var satir = new List<string>
                {
                    Kacir(s.DosyaAdi),
                    Kacir(s.TahminEdilen),
                    (s.Guven * 100).ToString("0.00", kultur),
                    Kacir(s.GercekEtiket ?? ""),
                    s.DogruMu switch { true => "Evet", false => "Hayir", null => "" }
                };
                foreach (string sinif in siniflar)
                {
                    float p = s.Skorlar.FirstOrDefault(k => k.Sinif == sinif)?.Olasilik ?? 0f;
                    satir.Add((p * 100).ToString("0.00", kultur));
                }
                yazici.WriteLine(string.Join(";", satir));
            }
        }

        private static string Kacir(string deger) =>
            deger.Contains(';') || deger.Contains('"') ? "\"" + deger.Replace("\"", "\"\"") + "\"" : deger;
    }
}
