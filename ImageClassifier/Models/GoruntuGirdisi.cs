namespace ImageClassifier.Models
{
    /// <summary>
    /// Modele verilen tek bir satır: görüntü dosyasının yolu ve (eğitimde) kategori etiketi.
    /// Tahmin sırasında Label boş bırakılır.
    /// </summary>
    public class GoruntuGirdisi
    {
        public string ImagePath { get; set; } = "";
        public string Label { get; set; } = "";
    }
}
