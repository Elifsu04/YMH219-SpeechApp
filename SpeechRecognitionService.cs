using System.Runtime.InteropServices;
using System.Speech.Recognition;

namespace SpeechApp;

/// <summary>
/// Konuşma tanıma (Speech-to-Text) işlemleri. SpeechRecognitionEngine'i sarar;
/// arayüzü bilmez, olaylarla bilgi verir. Olaylar arka plan iş parçacığından gelir.
/// </summary>
public class SpeechRecognitionService : IDisposable
{
    private readonly object _gate = new();
    private SpeechRecognitionEngine? _engine;

    public bool IsListening { get; private set; }

    public event Action<RecognitionResult>? Recognized;   // tamamlanan cümle
    public event Action<string>? Hypothesis;              // anlık tahmin (henüz kesin değil)
    public event Action<int>? AudioLevel;                 // mikrofon seviyesi 0-100
    public event Action<string>? Failed;                  // dinleme sırasında oluşan hata

    /// <summary>Bilgisayarda kurulu konuşma tanıma motorları. Hata olursa boş liste döner.</summary>
    public static IReadOnlyList<RecognizerInfo> GetRecognizers()
    {
        try
        {
            return SpeechRecognitionEngine.InstalledRecognizers();
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or PlatformNotSupportedException)
        {
            return Array.Empty<RecognizerInfo>();
        }
    }

    /// <summary>Varsayılan mikrofonu dinlemeye başlar. Başarısızlıkta SpeechServiceException fırlatır.</summary>
    public void Start(RecognizerInfo recognizer)
    {
        lock (_gate)
        {
            if (IsListening) return;

            SpeechRecognitionEngine? engine = null;
            try
            {
                engine = new SpeechRecognitionEngine(recognizer);
                engine.LoadGrammar(new DictationGrammar());
                engine.SetInputToDefaultAudioDevice(); // mikrofon yoksa InvalidOperationException

                engine.SpeechRecognized += OnSpeechRecognized;
                engine.SpeechHypothesized += OnSpeechHypothesized;
                engine.AudioLevelUpdated += OnAudioLevelUpdated;
                engine.RecognizeCompleted += OnRecognizeCompleted;

                engine.RecognizeAsync(RecognizeMode.Multiple);
            }
            catch (InvalidOperationException ex)
            {
                engine?.Dispose();
                throw new SpeechServiceException(
                    "Mikrofona erişilemedi. Bir mikrofonun bağlı olduğunu ve Windows Ayarlar → Gizlilik ve güvenlik → " +
                    "Mikrofon bölümünde masaüstü uygulamalarının mikrofonu kullanabildiğini kontrol edin.", ex);
            }
            catch (Exception ex) when (ex is ArgumentException or COMException or IOException
                                          or PlatformNotSupportedException or UnauthorizedAccessException)
            {
                engine?.Dispose();
                throw new SpeechServiceException(
                    $"Konuşma tanıma servisi başlatılamadı: {ex.Message}", ex);
            }

            _engine = engine;
            IsListening = true;
        }
    }

    /// <summary>Dinlemeyi durdurur ve motoru serbest bırakır.</summary>
    public void Stop()
    {
        SpeechRecognitionEngine? engine;
        lock (_gate)
        {
            engine = _engine;
            _engine = null;
            IsListening = false;
        }
        if (engine is null) return;

        engine.SpeechRecognized -= OnSpeechRecognized;
        engine.SpeechHypothesized -= OnSpeechHypothesized;
        engine.AudioLevelUpdated -= OnAudioLevelUpdated;
        engine.RecognizeCompleted -= OnRecognizeCompleted;

        try { engine.RecognizeAsyncCancel(); } catch (InvalidOperationException) { }
        engine.Dispose();
    }

    // ---------- Motor olayları ----------

    private void OnSpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
    {
        string text = e.Result.Text?.Trim() ?? "";
        if (text.Length == 0) return;

        Recognized?.Invoke(new RecognitionResult(DateTime.Now, text, e.Result.Confidence));
    }

    private void OnSpeechHypothesized(object? sender, SpeechHypothesizedEventArgs e) =>
        Hypothesis?.Invoke(e.Result.Text);

    private void OnAudioLevelUpdated(object? sender, AudioLevelUpdatedEventArgs e) =>
        AudioLevel?.Invoke(e.AudioLevel);

    private void OnRecognizeCompleted(object? sender, RecognizeCompletedEventArgs e)
    {
        if (e.Error is null) return;

        // Motorun kendi olayı içinde Dispose etmemek için ayrı bir iş parçacığında temizle.
        string message = $"Konuşma tanıma durdu: {e.Error.Message}";
        Task.Run(() =>
        {
            Stop();
            Failed?.Invoke(message);
        });
    }

    public void Dispose() => Stop();
}
