using SentenceTransformers.EmbeddingGemma2;

namespace UkenSearch.Core;

// The PC builder and the device must use exactly the same model and embedding space.
public static class EncoderSettings
{
    public const int Dimension = 768;
    public const string Profile = "EmbeddingGemma2-26.10.6453/768/normalized/search-query/document-title-v1";

    public static async Task<SentenceEncoder> LoadAsync(string modelPath)
    {
        var encoder = await SentenceEncoder.LoadAsync(modelPath,
            new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4) });
        encoder.OutputDimension = Dimension;
        encoder.Normalize = true;
        encoder.OverflowStrategy = InputOverflowStrategy.Error;
        return encoder;
    }

    public static void CheckVector(float[] vector)
    {
        if (vector.Length != Dimension || vector.Any(x => !float.IsFinite(x)) || vector.All(x => x == 0))
            throw new InvalidDataException("Nieprawidłowy embedding w bazie lub wyniku modelu.");
    }
}
