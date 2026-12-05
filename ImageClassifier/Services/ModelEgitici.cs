using System.Diagnostics;
using ImageClassifier.Models;
using Microsoft.ML;
using Microsoft.ML.Vision;

namespace ImageClassifier.Services
{
    /// <summary>
    /// ML.NET ImageClassificationTrainer ile transfer öğrenmesi (önceden eğitilmiş MobileNetV2 üzerine)
    /// yaparak görüntü sınıflandırma modeli eğitir ve .zip olarak kaydeder.
    /// </summary>
    public class ModelEgitici
    {
        private readonly MLContext ml = new MLContext(seed: 219);

        /// <summary>Eğitim sırasında indirilen TensorFlow modeli ve ara dosyaların tutulduğu klasör.</summary>
        public static string CalismaKlasoru => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YMH219-ImageClassifier", "calisma");

        public int Epoch { get; set; } = 40;

        public EgitimSonucu Egit(string egitimKlasoru, string? testKlasoru, string modelYolu, IProgress<string>? ilerleme = null)
        {
            var sure = Stopwatch.StartNew();

            List<GoruntuGirdisi> egitimVerisi = VeriSeti.KlasordenOku(egitimKlasoru);
            VeriSeti.EgitimIcinDogrula(egitimVerisi, egitimKlasoru);
            List<string> siniflar = egitimVerisi.Select(v => v.Label).Distinct().OrderBy(s => s).ToList();
            ilerleme?.Report($"Eğitim verisi: {egitimVerisi.Count} görüntü, {siniflar.Count} kategori ({string.Join(", ", siniflar)}).");

            IDataView tumVeri = ml.Data.ShuffleRows(ml.Data.LoadFromEnumerable(egitimVerisi), seed: 219);
            DataOperationsCatalog.TrainTestData bolme = ml.Data.TrainTestSplit(tumVeri, testFraction: 0.2, seed: 219);

            var onIsleme = ml.Transforms.Conversion.MapValueToKey(outputColumnName: "LabelAsKey", inputColumnName: nameof(GoruntuGirdisi.Label))
                .Append(ml.Transforms.LoadRawImageBytes(outputColumnName: "Image", imageFolder: null, inputColumnName: nameof(GoruntuGirdisi.ImagePath)));

            IDataView dogrulamaKumesi = onIsleme.Fit(bolme.TrainSet).Transform(bolme.TestSet);

            Directory.CreateDirectory(CalismaKlasoru);
            var secenekler = new ImageClassificationTrainer.Options
            {
                FeatureColumnName = "Image",
                LabelColumnName = "LabelAsKey",
                ValidationSet = dogrulamaKumesi,
                Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
                Epoch = Epoch,
                BatchSize = 10,
                LearningRate = 0.01f,
                WorkspacePath = CalismaKlasoru,
                TestOnTrainSet = false,
                ReuseTrainSetBottleneckCachedValues = false,
                ReuseValidationSetBottleneckCachedValues = false,
                MetricsCallback = m =>
                {
                    string? metin = MetrikMetni(m);
                    if (metin != null)
                        ilerleme?.Report(metin);
                }
            };

            var pipeline = onIsleme
                .Append(ml.MulticlassClassification.Trainers.ImageClassification(secenekler))
                .Append(ml.Transforms.Conversion.MapKeyToValue(outputColumnName: "PredictedLabel", inputColumnName: "PredictedLabel"));

            ilerleme?.Report("Eğitim başladı (ilk çalıştırmada MobileNetV2 modeli indirilir)...");
            ITransformer model = pipeline.Fit(bolme.TrainSet);

            string? klasor = Path.GetDirectoryName(modelYolu);
            if (!string.IsNullOrEmpty(klasor))
                Directory.CreateDirectory(klasor);
            ml.Model.Save(model, tumVeri.Schema, modelYolu);
            ilerleme?.Report("Model kaydedildi: " + modelYolu);

            double? testDogrulugu = null;
            var sinifDogruluklari = new Dictionary<string, double>();
            int testSayisi = 0;
            if (testKlasoru != null && Directory.Exists(testKlasoru))
            {
                ilerleme?.Report("Ayrı test kümesi değerlendiriliyor...");
                var siniflandirici = new GoruntuSiniflandirici();
                siniflandirici.ModeliYukle(modelYolu);
                List<TahminSonucu> sonuclar = siniflandirici.KlasordekileriTahminEt(testKlasoru, altKlasorlerDahil: true);
                testSayisi = sonuclar.Count;
                if (testSayisi > 0)
                {
                    testDogrulugu = sonuclar.Count(s => s.DogruMu == true) / (double)testSayisi;
                    foreach (var grup in sonuclar.Where(s => s.GercekEtiket != null).GroupBy(s => s.GercekEtiket!))
                        sinifDogruluklari[grup.Key] = grup.Count(s => s.DogruMu == true) / (double)grup.Count();
                }
            }

            sure.Stop();
            return new EgitimSonucu
            {
                Siniflar = siniflar,
                EgitimGoruntuSayisi = egitimVerisi.Count,
                TestGoruntuSayisi = testSayisi,
                Sure = sure.Elapsed,
                ModelYolu = modelYolu,
                TestDogrulugu = testDogrulugu,
                SinifDogruluklari = sinifDogruluklari
            };
        }

        private static string? MetrikMetni(ImageClassificationTrainer.ImageClassificationMetrics m)
        {
            if (m.Bottleneck != null)
                return (m.Bottleneck.Index + 1) % 25 == 0
                    ? $"Özellik çıkarma ({m.Bottleneck.DatasetUsed}): {m.Bottleneck.Index + 1} görüntü işlendi"
                    : null;
            if (m.Train != null)
                return $"Epoch {m.Train.Epoch + 1,3} | {m.Train.DatasetUsed,-10} | doğruluk %{m.Train.Accuracy * 100:0.0} | kayıp {m.Train.CrossEntropy:0.000}";
            return m.ToString();
        }
    }
}
