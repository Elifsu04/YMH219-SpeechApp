namespace SpeechApp;

/// <summary>Konuşma tanımanın ürettiği tek bir sonuç: zaman, metin ve güven oranı (0-1).</summary>
public record RecognitionResult(DateTime Time, string Text, float Confidence);
