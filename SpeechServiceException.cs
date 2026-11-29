namespace SpeechApp;

/// <summary>Ses sentezi veya konuşma tanıma sırasında oluşan, kullanıcıya gösterilecek anlaşılır hata.</summary>
public class SpeechServiceException : Exception
{
    public SpeechServiceException(string message) : base(message) { }

    public SpeechServiceException(string message, Exception inner) : base(message, inner) { }
}
