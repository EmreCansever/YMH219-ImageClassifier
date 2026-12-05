using System.Drawing;
using System.Runtime.InteropServices;
using ImageClassifier.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifier.Services
{
    /// <summary>
    /// Kaydedilmiş ML.NET modelini yükler ve görüntüler için tahmin üretir.
    /// </summary>
    public class GoruntuSiniflandirici
    {
        private readonly MLContext ml = new MLContext();
        private PredictionEngine<GoruntuGirdisi, GoruntuCiktisi>? motor;
        private string[] siniflar = Array.Empty<string>();

        public bool ModelYuklu => motor != null;
        public string? ModelYolu { get; private set; }
        public IReadOnlyList<string> Siniflar => siniflar;

        public void ModeliYukle(string modelYolu)
        {
            if (!File.Exists(modelYolu))
                throw new FileNotFoundException("Model dosyası bulunamadı. Önce modeli eğitin veya geçerli bir .zip model seçin.", modelYolu);

            ITransformer model;
            DataViewSchema girdiSemasi;
            try
            {
                model = ml.Model.Load(modelYolu, out girdiSemasi);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is FormatException || ex is InvalidDataException || ex is ArgumentException)
            {
                throw new InvalidDataException("Seçilen dosya geçerli bir ML.NET modeli değil: " + ex.Message, ex);
            }

            DataViewSchema ciktiSemasi = model.GetOutputSchema(girdiSemasi);
            string[] yeniSiniflar = SinifAdlariniOku(ciktiSemasi);
            if (yeniSiniflar.Length < 2)
                throw new InvalidDataException("Modelde sınıf (kategori) bilgisi bulunamadı; bu bir görüntü sınıflandırma modeli değil.");

            motor?.Dispose();
            motor = ml.Model.CreatePredictionEngine<GoruntuGirdisi, GoruntuCiktisi>(model);
            siniflar = yeniSiniflar;
            ModelYolu = modelYolu;
        }

        public TahminSonucu TahminEt(string goruntuYolu)
        {
            if (motor == null)
                throw new InvalidOperationException("Önce bir model yüklenmelidir.");
            GoruntuyuDogrula(goruntuYolu);

            GoruntuCiktisi cikti = motor.Predict(new GoruntuGirdisi { ImagePath = Path.GetFullPath(goruntuYolu) });
            var skorlar = new List<SinifSkoru>();
            for (int i = 0; i < cikti.Score.Length && i < siniflar.Length; i++)
                skorlar.Add(new SinifSkoru(siniflar[i], cikti.Score[i]));
            return new TahminSonucu(goruntuYolu, skorlar);
        }

        /// <summary>
        /// Klasördeki tüm görüntüleri tahmin eder. Alt klasörler dahil edilirse alt klasör adı gerçek etiket kabul edilir.
        /// Okunamayan dosyalar atlanır.
        /// </summary>
        public List<TahminSonucu> KlasordekileriTahminEt(string klasor, bool altKlasorlerDahil, IProgress<int>? ilerleme = null)
        {
            if (!Directory.Exists(klasor))
                throw new DirectoryNotFoundException("Klasör bulunamadı: " + klasor);

            var secenek = altKlasorlerDahil ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            List<string> dosyalar = Directory.GetFiles(klasor, "*.*", secenek).Where(VeriSeti.GoruntuDosyasiMi).OrderBy(d => d).ToList();

            var sonuclar = new List<TahminSonucu>();
            for (int i = 0; i < dosyalar.Count; i++)
            {
                string dosya = dosyalar[i];
                try
                {
                    TahminSonucu sonuc = TahminEt(dosya);
                    string ustKlasor = Path.GetFileName(Path.GetDirectoryName(dosya)) ?? "";
                    bool etiketli = siniflar.Contains(ustKlasor, StringComparer.OrdinalIgnoreCase);
                    sonuclar.Add(new TahminSonucu(dosya, sonuc.Skorlar) { GercekEtiket = etiketli ? ustKlasor : null });
                }
                catch (InvalidDataException)
                {
                    // bozuk / desteklenmeyen dosya: atla
                }
                ilerleme?.Report((i + 1) * 100 / dosyalar.Count);
            }
            return sonuclar;
        }

        /// <summary>Dosyanın var olduğunu ve geçerli bir görüntü olduğunu kontrol eder.</summary>
        public static void GoruntuyuDogrula(string yol)
        {
            if (!File.Exists(yol))
                throw new FileNotFoundException("Görüntü dosyası bulunamadı.", yol);
            if (!VeriSeti.GoruntuDosyasiMi(yol))
                throw new InvalidDataException($"Desteklenmeyen dosya türü: {Path.GetExtension(yol)} (desteklenenler: {string.Join(", ", VeriSeti.DesteklenenUzantilar)})");
            try
            {
                using var akis = File.OpenRead(yol);
                using var resim = Image.FromStream(akis, useEmbeddedColorManagement: false, validateImageData: true);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException || ex is ExternalException)
            {
                throw new InvalidDataException("Dosya okunamadı veya geçerli bir görüntü değil: " + Path.GetFileName(yol), ex);
            }
        }

        private static string[] SinifAdlariniOku(DataViewSchema sema)
        {
            var tampon = default(VBuffer<ReadOnlyMemory<char>>);

            DataViewSchema.Column? skor = sema.GetColumnOrNull("Score");
            if (skor != null && skor.Value.Annotations.Schema.GetColumnOrNull("SlotNames") != null)
            {
                skor.Value.Annotations.GetValue("SlotNames", ref tampon);
                if (tampon.Length > 0)
                    return tampon.DenseValues().Select(v => v.ToString()).ToArray();
            }

            DataViewSchema.Column? anahtar = sema.GetColumnOrNull("LabelAsKey");
            if (anahtar != null && anahtar.Value.Annotations.Schema.GetColumnOrNull("KeyValues") != null)
            {
                anahtar.Value.Annotations.GetValue("KeyValues", ref tampon);
                return tampon.DenseValues().Select(v => v.ToString()).ToArray();
            }
            return Array.Empty<string>();
        }
    }
}
