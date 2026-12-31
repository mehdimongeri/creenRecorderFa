using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace ScreenRecorderFa;
public partial class MainWindow : Window
{
    private Process? recorder;
    private string ffmpegPath => Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
    public MainWindow() { InitializeComponent(); FolderBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos); }
    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "انتخاب پوشه ذخیره ویدئو", InitialDirectory = Directory.Exists(FolderBox.Text) ? FolderBox.Text : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos) };
        if (dialog.ShowDialog() == true) FolderBox.Text = dialog.FolderName;
    }
    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(ffmpegPath)) { MessageBox.Show("فایل ffmpeg.exe کنار برنامه پیدا نشد.", "خطا"); return; }
        try
        {
            Directory.CreateDirectory(FolderBox.Text);
            string[] sizes = ["640:360","854:480","1280:720","1920:1080","2560:1440","3840:2160"];
            int index = Math.Clamp(QualityBox.SelectedIndex,0,5);
            string output = Path.Combine(FolderBox.Text, $"ScreenRecord_{DateTime.Now:yyyyMMdd_HHmmss}.mp4");
            var args = new List<string> { "-y", "-f gdigrab", "-framerate 60", "-i desktop" };
            int audioMode = AudioBox.SelectedIndex;
            if (audioMode == 1) { args.AddRange(["-f wasapi","-i default"]); }
            if (audioMode == 2)
            {
                args.AddRange(["-f wasapi","-i default","-f dshow", $"-i audio=\"{MicBox.Text.Trim()}\""]);
                args.AddRange(["-filter_complex", "\"[1:a][2:a]amix=inputs=2:duration=longest:dropout_transition=2[aout]\"", "-map 0:v", "-map \"[aout]\""]);
            }
            args.AddRange(["-vf", $"\"scale={sizes[index]}:force_original_aspect_ratio=decrease,pad={sizes[index]}:(ow-iw)/2:(oh-ih)/2\"", "-r 60", "-c:v libx264", "-preset veryfast", "-pix_fmt yuv420p", "-c:a aac", "-b:a 192k", "-movflags +faststart", $"\"{output}\""]);
            var psi = new ProcessStartInfo(ffmpegPath, string.Join(" ", args)) { UseShellExecute=false, CreateNoWindow=true, RedirectStandardError=true, RedirectStandardInput=true };
            recorder = new Process { StartInfo=psi, EnableRaisingEvents=true };
            recorder.Start();
            StartButton.IsEnabled=false; StopButton.IsEnabled=true; StatusText.Text="در حال ضبط…";
            _ = Task.Run(async () => { string err=await recorder.StandardError.ReadToEndAsync(); await recorder.WaitForExitAsync(); Dispatcher.Invoke(() => { StartButton.IsEnabled=true; StopButton.IsEnabled=false; StatusText.Text=recorder.ExitCode==0 ? $"ذخیره شد: {output}" : "ضبط متوقف شد؛ تنظیم ورودی صدا یا FFmpeg را بررسی کنید."; }); });
        }
        catch(Exception ex) { MessageBox.Show(ex.Message,"خطا در شروع ضبط"); StartButton.IsEnabled=true; StopButton.IsEnabled=false; }
    }
    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        try { if (recorder is { HasExited:false }) { recorder.StandardInput.WriteLine("q"); } }
        catch { try { recorder?.Kill(true); } catch { } }
        StatusText.Text="در حال نهایی‌سازی فایل…";
    }
}