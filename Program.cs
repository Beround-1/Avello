using System.Reflection;
using System.Text.Json;
using Microsoft.Web.WebView2.WinForms;

namespace Avello;

static class Program
{
    internal static Stream Resource(string file) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream(file) ?? throw new FileNotFoundException(file);

    internal static string Read(string file)
    {
        using var reader = new StreamReader(Resource(file));
        return reader.ReadToEnd();
    }

    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        string? link = args.Length == 2 && args[0] == "--url" ? args[1] : null;
        bool test = link == null && (args.Contains("--smoke") || args.Contains("--bench") || args.Contains("--startup-check") || args.Contains("--frames"));
        string instance = @"Local\Avello_Desktop" + (test ? "_test" : "");
        using var mutex = new Mutex(true, instance, out bool first);
        using var wake = new EventWaitHandle(false, EventResetMode.AutoReset, instance + "_show", out bool canWake);
        if (!first)
        {
            if (link != null && Browser.SendLink(link)) return;
            if (!canWake) wake.Set();
            else MessageBox.Show("Закройте окно предыдущей версии Avello и повторите запуск.", "Avello");
            return;
        }
        try
        {
            var profile = test ? Path.Combine(Path.GetTempPath(), "Avello-test-" + Guid.NewGuid())
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Avello", "Profile");
            if(args.Contains("--startup-check") && Guid.TryParse(args.Last(),out var checkId))
                profile=Path.Combine(Path.GetTempPath(),"Avello-launch-check-"+checkId);
            Directory.CreateDirectory(profile);
            using var browser = new Browser(profile, test);
            var listener = ThreadPool.RegisterWaitForSingleObject(wake, (_, _) =>
            {
                if (!browser.IsHandleCreated || browser.IsDisposed) return;
                try { browser.BeginInvoke(browser.ShowExisting); }
                catch (InvalidOperationException) { }
            }, null, Timeout.Infinite, false);
            if (!test)
            {
                _ = browser.Listen(link);
                _ = Updates.Watch();
            }
            Application.Run(browser);
            listener.Unregister(null);
            if (!test)
            {
                wake.Dispose();
                mutex.Dispose();
                Updates.InstallOnExit();
            }
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Avello"); }
    }
}

sealed class Tab(int id)
{
    public readonly int Id = id;
    public string Url = "", Title = "";
    public WebView2? View;
    public bool Busy, Suspending, Audio, Muted, Asleep, Back, Forward;
    public bool Parked, Keep, SafeGet, CanDrop;
    public int ScrollY;
    public string RestoreUrl = "";
    public double Zoom = 1;
    public DateTime Inactive = DateTime.UtcNow;
}

sealed record Visit(string url, string title, DateTime date);

sealed class Prefs
{
    public bool blockAds {get;set;} = true;
    public List<string> allowedSites {get;set;} = [];
    public string shieldRevision {get;set;} = "";
    public JsonElement? options { get; set; }
    public List<Visit> history { get; set; } = [];
    public List<DownloadItem> transfers { get; set; } = [];
    public List<string> session { get; set; } = [];
    public int active { get; set; }
    public bool maximized { get; set; }
    public int width { get; set; }
    public int height { get; set; }

    public int Number(string name, int fallback) =>
        options is JsonElement o && o.TryGetProperty(name, out var item) &&
        item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out int n) ? n : fallback;

    public bool On(string name, bool fallback = false) =>
        options is JsonElement o && o.TryGetProperty(name, out var item) ? item.ValueKind == JsonValueKind.True : fallback;

    public static Prefs Load(string file)
    {
        if (!File.Exists(file)) return new();
        try { return JsonSerializer.Deserialize<Prefs>(File.ReadAllText(file)) ?? new(); }
        catch (JsonException) { File.Move(file, file + ".broken-" + DateTime.UtcNow.Ticks); return new(); }
    }

    public void Save(string file)
    {
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(this));
        File.Move(file + ".tmp", file, true);
    }

    public Prefs Snapshot()
    {
        var copy = (Prefs)MemberwiseClone();
        copy.history = [..history];
        copy.transfers = [..transfers];
        copy.allowedSites = [..allowedSites];
        return copy;
    }
}
