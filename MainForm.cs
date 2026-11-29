using System.Speech.Recognition;
using System.Text;

namespace SpeechApp;

/// <summary>
/// Ana pencere: sol tarafta Text-to-Speech, sağ tarafta Speech-to-Text.
/// Üstteki durum bandı hangi işlemin aktif olduğunu gösterir.
/// </summary>
public class MainForm : Form
{
    private readonly TextToSpeechService? _tts;
    private readonly string? _ttsInitError;
    private readonly SpeechRecognitionService _stt = new();
    private readonly List<RecognizerInfo> _recognizers;
    private readonly List<RecognitionResult> _results = new();

    // Durum
    private readonly Label _lblStatus = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 13, FontStyle.Bold),
        ForeColor = Color.White
    };

    // Text-to-Speech
    private readonly TextBox _txtSpeak = new() { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, HideSelection = false, Font = new Font("Segoe UI", 11) };
    private readonly ComboBox _cmbVoice = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TrackBar _trkRate = new() { Dock = DockStyle.Fill, Minimum = -10, Maximum = 10, Value = 0, TickFrequency = 5 };
    private readonly TrackBar _trkVolume = new() { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100, Value = 100, TickFrequency = 25 };
    private readonly Label _lblRate = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Text = "0" };
    private readonly Label _lblVolume = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Text = "100" };
    private readonly Button _btnSpeak = new() { Text = "Oku (Başlat)", Size = new Size(115, 34) };
    private readonly Button _btnPause = new() { Text = "Duraklat", Size = new Size(95, 34) };
    private readonly Button _btnStopSpeak = new() { Text = "Durdur", Size = new Size(85, 34) };
    private readonly Button _btnClearSpeak = new() { Text = "Temizle", Size = new Size(85, 34) };

    // Speech-to-Text
    private readonly ComboBox _cmbRecognizer = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button _btnListen = new() { Text = "Dinlemeyi Başlat", Size = new Size(135, 34) };
    private readonly Button _btnStopListen = new() { Text = "Durdur", Size = new Size(85, 34) };
    private readonly Button _btnClearRecognized = new() { Text = "Temizle", Size = new Size(85, 34) };
    private readonly Button _btnSave = new() { Text = "Kaydet (.txt)", Size = new Size(105, 34) };
    private readonly ProgressBar _pbLevel = new() { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100, Margin = new Padding(3, 8, 3, 8) };
    private readonly Label _lblHypothesis = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private readonly TextBox _txtRecognized = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White, Font = new Font("Segoe UI", 11) };
    private readonly ListView _lvResults = new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };

    public MainForm()
    {
        Text = "YMH219 - Speech-to-Text / Text-to-Speech";
        ClientSize = new Size(1080, 680);
        MinimumSize = new Size(940, 580);
        StartPosition = FormStartPosition.CenterScreen;

        try
        {
            _tts = new TextToSpeechService();
        }
        catch (Exception ex)
        {
            // Konuşma sentezi başlatılamazsa uygulama açılmaya devam eder; hata Oku'ya basınca gösterilir.
            _ttsInitError = ex.Message;
        }

        _recognizers = SpeechRecognitionService.GetRecognizers().ToList();

        BuildLayout();
        PopulateVoices();
        PopulateRecognizers();
        WireEvents();
        UpdateUi();
    }

    // ---------- Arayüz ----------

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(10)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(_lblStatus, 0, 0);
        root.SetColumnSpan(_lblStatus, 2);
        root.Controls.Add(BuildSpeakGroup(), 0, 1);
        root.Controls.Add(BuildListenGroup(), 1, 1);
        Controls.Add(root);
    }

    private GroupBox BuildSpeakGroup()
    {
        var group = new GroupBox { Text = "Metin → Ses (Text-to-Speech)", Dock = DockStyle.Fill };

        var settings = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3 };
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        for (int i = 0; i < 3; i++)
            settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

        settings.Controls.Add(MakeLabel("Ses:"), 0, 0);
        settings.Controls.Add(_cmbVoice, 1, 0);
        settings.SetColumnSpan(_cmbVoice, 2);
        settings.Controls.Add(MakeLabel("Hız:"), 0, 1);
        settings.Controls.Add(_trkRate, 1, 1);
        settings.Controls.Add(_lblRate, 2, 1);
        settings.Controls.Add(MakeLabel("Ses düzeyi:"), 0, 2);
        settings.Controls.Add(_trkVolume, 1, 2);
        settings.Controls.Add(_lblVolume, 2, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill };
        buttons.Controls.AddRange(new Control[] { _btnSpeak, _btnPause, _btnStopSpeak, _btnClearSpeak });

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(6) };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.Controls.Add(_txtSpeak, 0, 0);
        layout.Controls.Add(settings, 0, 1);
        layout.Controls.Add(buttons, 0, 2);

        group.Controls.Add(layout);
        return group;
    }

    private GroupBox BuildListenGroup()
    {
        var group = new GroupBox { Text = "Ses → Metin (Speech-to-Text)", Dock = DockStyle.Fill };

        var recognizerRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        recognizerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        recognizerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        recognizerRow.Controls.Add(MakeLabel("Tanıma dili:"), 0, 0);
        recognizerRow.Controls.Add(_cmbRecognizer, 1, 0);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill };
        buttons.Controls.AddRange(new Control[] { _btnListen, _btnStopListen, _btnClearRecognized, _btnSave });

        var levelRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        levelRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        levelRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        levelRow.Controls.Add(MakeLabel("Mikrofon:"), 0, 0);
        levelRow.Controls.Add(_pbLevel, 1, 0);

        _lvResults.Columns.Add("Saat", 75);
        _lvResults.Columns.Add("Güven", 60);
        _lvResults.Columns.Add("Tanınan metin", 320);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(6) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));   // tanıma dili
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));   // butonlar
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));   // mikrofon seviyesi
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));   // anlık tahmin
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));    // tanınan metin
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));    // zaman damgalı liste
        layout.Controls.Add(recognizerRow, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        layout.Controls.Add(levelRow, 0, 2);
        layout.Controls.Add(_lblHypothesis, 0, 3);
        layout.Controls.Add(_txtRecognized, 0, 4);
        layout.Controls.Add(_lvResults, 0, 5);

        group.Controls.Add(layout);
        return group;
    }

    private static Label MakeLabel(string text) =>
        new() { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

    private void PopulateVoices()
    {
        var voices = _tts?.GetVoices() ?? new List<VoiceItem>();
        if (voices.Count == 0)
        {
            _cmbVoice.Items.Add("(kurulu ses bulunamadı)");
            _cmbVoice.SelectedIndex = 0;
            return;
        }

        foreach (var voice in voices)
            _cmbVoice.Items.Add(voice);

        // Türkçe ses varsa onu varsayılan yap
        int turkish = voices.FindIndex(v => v.Culture.StartsWith("tr", StringComparison.OrdinalIgnoreCase));
        _cmbVoice.SelectedIndex = turkish >= 0 ? turkish : 0;
    }

    private void PopulateRecognizers()
    {
        if (_recognizers.Count == 0)
        {
            _cmbRecognizer.Items.Add("(kurulu tanıma motoru bulunamadı)");
            _cmbRecognizer.SelectedIndex = 0;
            return;
        }

        foreach (var info in _recognizers)
            _cmbRecognizer.Items.Add($"{info.Culture.DisplayName} - {info.Name}");

        int turkish = _recognizers.FindIndex(r => r.Culture.TwoLetterISOLanguageName == "tr");
        _cmbRecognizer.SelectedIndex = turkish >= 0 ? turkish : 0;
    }

    private void WireEvents()
    {
        _btnSpeak.Click += BtnSpeak_Click;
        _btnPause.Click += BtnPause_Click;
        _btnStopSpeak.Click += (_, _) => _tts?.Stop();
        _btnClearSpeak.Click += (_, _) => { _txtSpeak.Clear(); _txtSpeak.Focus(); };
        _trkRate.ValueChanged += (_, _) => _lblRate.Text = _trkRate.Value.ToString();
        _trkVolume.ValueChanged += (_, _) => _lblVolume.Text = _trkVolume.Value.ToString();

        _btnListen.Click += BtnListen_Click;
        _btnStopListen.Click += (_, _) => { _stt.Stop(); UpdateUi(); };
        _btnClearRecognized.Click += BtnClearRecognized_Click;
        _btnSave.Click += BtnSave_Click;

        if (_tts is not null)
        {
            _tts.Progress += (position, count) => RunOnUi(() => HighlightSpokenText(position, count));
            _tts.Finished += error => RunOnUi(() => OnSpeakFinished(error));
        }

        _stt.Recognized += result => RunOnUi(() => OnRecognized(result));
        _stt.Hypothesis += text => RunOnUi(() => { if (_stt.IsListening) _lblHypothesis.Text = $"Algılanıyor: {text}"; });
        _stt.AudioLevel += level => RunOnUi(() => { if (_stt.IsListening) _pbLevel.Value = Math.Clamp(level, 0, 100); });
        _stt.Failed += message => RunOnUi(() => { ShowError(message); UpdateUi(); });
    }

    /// <summary>Durum bandını ve butonların açık/kapalı durumunu servislerin gerçek durumuna göre günceller.</summary>
    private void UpdateUi()
    {
        bool speaking = _tts?.IsBusy == true;
        bool paused = speaking && _tts!.IsPaused;
        bool listening = _stt.IsListening;
        bool idle = !speaking && !listening;

        if (paused)
        {
            _lblStatus.Text = "● DURAKLATILDI - metin okuma bekletiliyor";
            _lblStatus.BackColor = Color.DarkOrange;
        }
        else if (speaking)
        {
            _lblStatus.Text = "● SESLENDİRİLİYOR - metin okunuyor";
            _lblStatus.BackColor = Color.SeaGreen;
        }
        else if (listening)
        {
            _lblStatus.Text = "● DİNLENİYOR - mikrofon açık, konuşabilirsiniz";
            _lblStatus.BackColor = Color.Firebrick;
        }
        else
        {
            _lblStatus.Text = "● BEKLEMEDE - aktif işlem yok";
            _lblStatus.BackColor = Color.SlateGray;
        }
        Text = $"YMH219 - Speech-to-Text / Text-to-Speech  [{_lblStatus.Text.Substring(2).Split(' ')[0]}]";

        // Text-to-Speech
        _btnSpeak.Enabled = idle;
        _btnPause.Enabled = speaking;
        _btnPause.Text = paused ? "Devam Et" : "Duraklat";
        _btnStopSpeak.Enabled = speaking;
        _btnClearSpeak.Enabled = idle;
        _txtSpeak.ReadOnly = !idle;
        _cmbVoice.Enabled = idle;
        _trkRate.Enabled = idle;
        _trkVolume.Enabled = idle;

        // Speech-to-Text
        _btnListen.Enabled = idle;
        _btnStopListen.Enabled = listening;
        _cmbRecognizer.Enabled = idle;
        _btnSave.Enabled = _results.Count > 0;

        if (!listening)
        {
            _pbLevel.Value = 0;
            _lblHypothesis.Text = "";
        }
    }

    /// <summary>Arka plan iş parçacığından gelen çağrıyı arayüz iş parçacığında çalıştırır.</summary>
    private void RunOnUi(Action action)
    {
        if (IsDisposed) return;

        if (InvokeRequired)
        {
            try { BeginInvoke(action); }
            catch (InvalidOperationException) { /* form kapanıyor olabilir */ }
        }
        else
        {
            action();
        }
    }

    // ---------- Text-to-Speech olayları ----------

    private void BtnSpeak_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtSpeak.Text))
        {
            ShowWarning("Lütfen okutmak istediğiniz metni yazın.");
            return;
        }
        if (_tts is null)
        {
            ShowError($"Metin okuma servisi başlatılamadı: {_ttsInitError}");
            return;
        }
        if (_cmbVoice.SelectedItem is not VoiceItem voice)
        {
            ShowError("Bilgisayarda kurulu bir ses bulunamadı. Windows Ayarlar → Zaman ve dil → Konuşma bölümünden bir ses ekleyin.");
            return;
        }

        try
        {
            _tts.Speak(_txtSpeak.Text, voice.Name, _trkRate.Value, _trkVolume.Value);
        }
        catch (SpeechServiceException ex)
        {
            ShowError(ex.Message);
        }
        UpdateUi();
    }

    private void BtnPause_Click(object? sender, EventArgs e)
    {
        if (_tts is null) return;

        if (_tts.IsPaused) _tts.Resume();
        else _tts.Pause();
        UpdateUi();
    }

    /// <summary>Okunan kelimeyi metin kutusunda seçili göstererek geri bildirim verir.</summary>
    private void HighlightSpokenText(int position, int count)
    {
        if (_tts?.IsBusy != true) return;

        if (position >= 0 && position + count <= _txtSpeak.TextLength)
            _txtSpeak.Select(position, count);
    }

    private void OnSpeakFinished(string? error)
    {
        _txtSpeak.Select(0, 0);
        if (error is not null)
            ShowError($"Okuma sırasında hata oluştu: {error}");
        UpdateUi();
    }

    // ---------- Speech-to-Text olayları ----------

    private void BtnListen_Click(object? sender, EventArgs e)
    {
        if (_recognizers.Count == 0)
        {
            ShowError("Bilgisayarda kurulu bir konuşma tanıma motoru bulunamadı. " +
                      "Windows ayarlarından konuşma tanımayı destekleyen bir dil (ör. İngilizce) ekleyin.");
            return;
        }

        try
        {
            _stt.Start(_recognizers[_cmbRecognizer.SelectedIndex]);
        }
        catch (SpeechServiceException ex)
        {
            ShowError(ex.Message);
        }
        UpdateUi();
    }

    private void OnRecognized(RecognitionResult result)
    {
        _results.Add(result);

        _txtRecognized.AppendText(result.Text + Environment.NewLine);

        var item = new ListViewItem(new[] { result.Time.ToString("HH:mm:ss"), $"{result.Confidence:P0}", result.Text });
        _lvResults.Items.Add(item);
        item.EnsureVisible();

        _btnSave.Enabled = true;
    }

    private void BtnClearRecognized_Click(object? sender, EventArgs e)
    {
        _results.Clear();
        _txtRecognized.Clear();
        _lvResults.Items.Clear();
        UpdateUi();
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (_results.Count == 0)
        {
            ShowWarning("Kaydedilecek bir sonuç yok. Önce 'Dinlemeyi Başlat' deyip konuşun.");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Tanınan metni kaydet",
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"konusma_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            using var writer = new StreamWriter(dialog.FileName, false, Encoding.UTF8);
            foreach (var r in _results)
                writer.WriteLine($"[{r.Time:yyyy-MM-dd HH:mm:ss}] ({r.Confidence:P0}) {r.Text}");

            MessageBox.Show($"{_results.Count} satır kaydedildi:\n{dialog.FileName}",
                "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError($"Dosya kaydedilemedi:\n{ex.Message}");
        }
    }

    // ---------- Yardımcılar ----------

    private static void ShowError(string message) =>
        MessageBox.Show(message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private static void ShowWarning(string message) =>
        MessageBox.Show(message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _stt.Stop();
        _tts?.Stop();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tts?.Dispose();
            _stt.Dispose();
        }
        base.Dispose(disposing);
    }
}
