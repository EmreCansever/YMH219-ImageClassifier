using Microsoft.ML.Data;

namespace ImageClassifier.Models
{
    /// <summary>
    /// Modelin ham çıktısı: tahmin edilen etiket ve her sınıf için olasılık (Score).
    /// </summary>
    public class GoruntuCiktisi
    {
        [ColumnName("PredictedLabel")]
        public string PredictedLabel { get; set; } = "";

        [ColumnName("Score")]
        public float[] Score { get; set; } = Array.Empty<float>();
    }
}
