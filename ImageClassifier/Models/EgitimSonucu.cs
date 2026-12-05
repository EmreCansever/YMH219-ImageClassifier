namespace ImageClassifier.Models
{
    /// <summary>
    /// Model eğitiminin özeti: kullanılan veri, süre ve ayrı test kümesindeki doğruluk.
    /// </summary>
    public class EgitimSonucu
    {
        public required IReadOnlyList<string> Siniflar { get; init; }
        public int EgitimGoruntuSayisi { get; init; }
        public int TestGoruntuSayisi { get; init; }
        public TimeSpan Sure { get; init; }
        public string ModelYolu { get; init; } = "";

        /// <summary>Test kümesinde doğru tahmin oranı (0-1). Test kümesi yoksa null.</summary>
        public double? TestDogrulugu { get; init; }

        /// <summary>Sınıf başına test doğruluğu (0-1).</summary>
        public IReadOnlyDictionary<string, double> SinifDogruluklari { get; init; } = new Dictionary<string, double>();
    }
}
