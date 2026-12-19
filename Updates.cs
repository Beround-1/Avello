using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace Avello;

static class Updates
{
    const string Base = "https://anisolo.online/avello/";
    const string PublicKey = "MIIBojANBgkqhkiG9w0BAQEFAAOCAY8AMIIBigKCAYEAo66GYZe2W/wx7nW6XVlFvwpt1IXxWkSXYzygdA+l5nXXMQIJ8HsM8zAopLW9rW5U+Tx7BTijX8s/kOFJHdrlO/ukH2hxTAqsITOAVTQmVAThS2sAzpDuMb5MfkBVD9184Egjeldl+sCLHqxOCGgBZGzW26yi40NYt1nzZH5jf1GYumFe9KgVk4bJ1rIwFqjHqM/Fq0nu/UHBex9gAqiMR+TCgIesHa2KmSXSD5eqAeuV2a+Oh3HSXPOMqId0VSy/0VfOdCWd/TnEqRYKU3z0TYFaTGOGXQRugWle7Re5L1GaCSTFOOLH1z4zYm2FXslL4PcFG1uoBIXIu7ygRwMUc/EoAL6ycUt5N1OgWa5Jl/JverR/ipJXBUqwpZR9t+CKPX3ijEYF2JOnIxVNesf4vcf/ooBycg4dmH6vyuCbMzuvSjLxbkqMJ6Q3rONJb1s8vny3oTBvsFDDesZ/EXKyGdGNsCpKS9OI56NLCHGVsPjSi+lbD95TL1FajMwaiT0JAgMBAAE=";
    static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromMinutes(4), MaxResponseContentBufferSize = 96 * 1024 * 1024 };
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Avello", "Updates");
    static Release? pending;
    record Release(string version, string sha256, string signature)
    {
        internal string FilePath => Path.Combine(Folder, $"Avello-{version}.exe");
        internal bool Valid()
        {
            using var key = RSA.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(PublicKey), out _);
            return key.VerifyData(System.Text.Encoding.UTF8.GetBytes($"Avello|{version}|{sha256}"),
                Convert.FromBase64String(signature), HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        }
    }

    public static async Task Watch()
    {
        if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "Avello.installed"))) return;
        await Task.Delay(TimeSpan.FromSeconds(12));
        do
        {
            try
            {
                var json = await Client.GetStringAsync(Base + "latest.json");
                var release = JsonSerializer.Deserialize<Release>(json)!;
                if (release.Valid() && Version.Parse(release.version + ".0") > typeof(Updates).Assembly.GetName().Version!)
                {
                    Directory.CreateDirectory(Folder);
                    var path = release.FilePath;
                    var bytes = await Client.GetByteArrayAsync(Base + $"releases/{release.version}/AvelloSetup.exe");
                    if (Convert.ToHexString(SHA256.HashData(bytes)) != release.sha256) return;
                    await File.WriteAllBytesAsync(path + ".part", bytes);
                    File.Move(path + ".part", path, true);
                    pending = release;
                    return;
                }
            }
            catch (Exception ex) { Debug.WriteLine(ex.Message); }
            await Task.Delay(TimeSpan.FromHours(12));
        } while (true);
    }

    public static void InstallOnExit()
    {
        if (pending is not {} release) return;
        try
        {
            using var stream = File.OpenRead(release.FilePath);
            if (Convert.ToHexString(SHA256.HashData(stream)) != release.sha256) return;
            Process.Start(new ProcessStartInfo(release.FilePath, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /UPDATE=1")
                { UseShellExecute = false, WorkingDirectory = Folder })?.Dispose();
        }
        catch (Exception ex) { Debug.WriteLine(ex.Message); }
    }
}
