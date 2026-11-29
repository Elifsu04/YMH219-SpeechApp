using System.Speech.Synthesis;

namespace SpeechApp;

/// <summary>ComboBox'ta gösterilen ses bilgisi.</summary>
public record VoiceItem(string Name, string Culture)
{
    public override string ToString() => $"{Name} ({Culture})";
}

/// <summary>
/// Metin okutma (Text-to-Speech) işlemleri. SpeechSynthesizer'ı sarar;
/// arayüzü bilmez, olaylarla (event) bilgi verir. Olaylar arka plan iş parçacığından gelebilir.
/// </summary>
public class TextToSpeechService : IDisposable
{
    private readonly SpeechSynthesizer _synth = new();

    /// <summary>Okuma başlatıldı ve henüz bitmedi (duraklatılmış olsa bile true).</summary>
    public bool IsBusy { get; private set; }
    public bool IsPaused { get; private set; }

    /// <summary>Okunmakta olan bölüm: (karakter konumu, karakter sayısı).</summary>
    public event Action<int, int>? Progress;

    /// <summary>Okuma bitti veya durduruldu. Parametre: hata varsa mesajı, yoksa null.</summary>
    public event Action<string?>? Finished;

    public TextToSpeechService()
    {
        _synth.SpeakProgress += (_, e) => Progress?.Invoke(e.CharacterPosition, e.CharacterCount);
        _synth.SpeakCompleted += OnSpeakCompleted;
    }

    public List<VoiceItem> GetVoices() =>
        _synth.GetInstalledVoices()
            .Where(v => v.Enabled)
            .Select(v => new VoiceItem(v.VoiceInfo.Name, v.VoiceInfo.Culture.Name))
            .ToList();

    /// <summary>Metni okumaya başlar. Rate: -10..10, Volume: 0..100.</summary>
    public void Speak(string text, string voiceName, int rate, int volume)
    {
        if (IsBusy)
            throw new SpeechServiceException("Zaten bir metin okunuyor.");

        IsBusy = true;
        IsPaused = false;
        try
        {
            _synth.SelectVoice(voiceName);
            _synth.Rate = Math.Clamp(rate, -10, 10);
            _synth.Volume = Math.Clamp(volume, 0, 100);
            _synth.SpeakAsync(text);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            IsBusy = false;
            throw new SpeechServiceException(
                "Metin okutulamadı. Seçili ses kullanılamıyor ya da ses çıkış aygıtı bulunamıyor. " +
                "Hoparlör/kulaklığın bağlı olduğunu kontrol edip başka bir ses seçmeyi deneyin.", ex);
        }
    }

    public void Pause()
    {
        if (!IsBusy || IsPaused) return;
        _synth.Pause();
        IsPaused = true;
    }

    public void Resume()
    {
        if (!IsBusy || !IsPaused) return;
        _synth.Resume();
        IsPaused = false;
    }

    /// <summary>Okumayı iptal eder. Bitiş, Finished olayıyla bildirilir.</summary>
    public void Stop()
    {
        if (!IsBusy) return;

        if (IsPaused)
        {
            _synth.Resume(); // duraklatılmış sentezleyici iptal edilmeden önce devam ettirilmeli
            IsPaused = false;
        }
        _synth.SpeakAsyncCancelAll();
    }

    private void OnSpeakCompleted(object? sender, SpeakCompletedEventArgs e)
    {
        IsBusy = false;
        IsPaused = false;
        Finished?.Invoke(e.Error?.Message);
    }

    public void Dispose()
    {
        _synth.SpeakCompleted -= OnSpeakCompleted;
        try { _synth.SpeakAsyncCancelAll(); } catch (InvalidOperationException) { }
        _synth.Dispose();
    }
}
