using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-26: real updater selection/hash boundaries. No network here:
// only declared release JSON fixtures are evaluated.
internal static class UpdateProductionTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-26 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/08 {label}");
    }

    private static string Release(string tag, bool draft = false, string? setupUrl = null,
        string digest = "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")
    {
        var pre = tag.Contains("-beta.") ? "true" : "false";
        var setup = $"SentinelCore-{tag}-Setup-PerUser.exe";
        setupUrl ??= $"https://github.com/JoaoL0pez/SentinelCore/releases/download/{tag}/{setup}";
        return "{\"tag_name\":\"" + tag + "\",\"draft\":" + (draft ? "true" : "false") +
            ",\"prerelease\":" + pre + ",\"body\":\"notas\",\"assets\":[" +
            "{\"name\":\"" + setup + "\",\"size\":47130776,\"digest\":\"" + digest +
            "\",\"browser_download_url\":\"" + setupUrl + "\"}," +
            "{\"name\":\"SHA256SUMS.txt\",\"size\":221,\"browser_download_url\":" +
            "\"https://github.com/JoaoL0pez/SentinelCore/releases/download/" + tag + "/SHA256SUMS.txt\"}]}";
    }

    private static UpdateCandidate? Select(string json, string installed = "v0.1.0-beta.2") =>
        UpdateProduction.SelectCandidate(Encoding.UTF8.GetBytes(json), installed);

    internal static void Run()
    {
        Check(Select("[" + Release("v0.1.0-beta.3") + "]") is { Version: "v0.1.0-beta.3" },
            "newer official release selected");
        Check(Select("[" + Release("v0.1.0-beta.2") + "," + Release("v0.1.0-beta.1") + "]") is null,
            "equal and older never selected no downgrade");
        Check(Select("[" + Release("v0.1.0-beta.4", draft: true) + "," + Release("v0.1.0-beta.3") + "]")
                is { Version: "v0.1.0-beta.3" },
            "draft ignored highest published wins");
        Check(Select("[" + Release("v0.1.0-beta.3",
                setupUrl: "https://example.invalid/SentinelCore-v0.1.0-beta.3-Setup-PerUser.exe") + "]") is null,
            "foreign download url refused");
        Check(Select("[" + Release("v0.1.0-beta.3", digest: "sha256:xyz") + "]") is null,
            "malformed asset digest refused");
        Check(UpdateProduction.ExpectedHash(
                "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa  SentinelCore-v0.1.0-beta.3-Setup-PerUser.exe\n",
                "SentinelCore-v0.1.0-beta.3-Setup-PerUser.exe")
                == "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            && UpdateProduction.ExpectedHash("sem hash aqui", "x.exe") is null,
            "sha256sums parsed exact asset only");
        Check(UpdateProduction.InstalledVersion("{\"public_version\":\"v0.1.0-beta.2\"}", "1.0.0+abc")
                == "v0.1.0-beta.2"
            && UpdateProduction.InstalledVersion(null, "0.1.0-beta.3") == "v0.1.0-beta.3"
            && UpdateProduction.InstalledVersion(null, "1.0.0+abc") is null,
            "installed version manifest or beta build never dev");
        Check(Select("[]") is null && Select("nao-json") is null
            && Select("[" + Release("v0.1.0-beta.3") + "]", "desconhecida") is null,
            "empty malformed unknown installed unavailable");
        Console.WriteLine("DESK-26 real github updater boundaries: 8 tests passed.");
    }
}
