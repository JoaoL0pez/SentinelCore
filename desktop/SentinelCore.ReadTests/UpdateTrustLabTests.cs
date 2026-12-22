using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class UpdateTrustLabTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/12 {label}"); }
        const string current = "v2.1.0-beta.1", newer = "v2.1.0-beta.2";
        string Row(string version) => JsonSerializer.Serialize(new { tag_name = version, draft = false, prerelease = version.Contains("-beta."), body = "fixture" });
        string List(params string[] rows) => "[" + string.Join(",", rows) + "]";
        UpdatePageLab Page(string body, int status = 200, string media = "application/json") => new(status, media, new MemoryStream(Encoding.UTF8.GetBytes(body)));
        var requests = new List<string>();
        UpdateObservation RunPages(params string[] pages)
        {
            requests.Clear();
            return UpdateTransportLab.Check(true, current, UpdateChannel.Beta, (uri, _) => { requests.Add(uri.AbsoluteUri); return Page(pages[requests.Count-1]); });
        }
        int calls = 0;
        Check(UpdateTransportLab.Check(false,current,UpdateChannel.Beta, (_,_) => { calls++; return Page("[]"); }).State == "indisponivel" && calls == 0, "consent before fixture transport");
        Check(RunPages(List(Row(newer)), "[]").Version == newer && requests.SequenceEqual(new[]{"https://api.github.com/repos/JoaoL0pez/SentinelCore/releases?per_page=25&page=1","https://api.github.com/repos/JoaoL0pez/SentinelCore/releases?per_page=25&page=2"}), "fixed sequential origin and terminal page");
        string first = List(Enumerable.Range(1,24).Select(i=>Row($"v1.0.{i}")).Append(Row(newer)).ToArray());
        Check(RunPages(first,List(Row("v2.1.0")),"[]").Version == "v2.1.0", "highest release across pages");
        Check(RunPages("[]").State == "sem_nova_versao" && requests.Count == 1, "empty complete catalogue");
        string full = List(Enumerable.Range(1,25).Select(i=>Row($"v3.0.{i}")).ToArray());
        string second = List(Enumerable.Range(26,25).Select(i=>Row($"v3.0.{i}")).ToArray());
        Check(RunPages(full,second,List(Row("v3.0.51"))).State == "indisponivel" && requests.Count == 3 && RunPages(List(Row(newer)),List(Row("v2.1.0")),"[]").State == "indisponivel", "page ceiling never implies completeness");
        Check(RunPages(first,List(Row(newer)),"[]").State == "indisponivel", "cross page duplicate denied");
        Check(new[]{301,403,404,429,500}.All(status => UpdateTransportLab.Check(true,current,UpdateChannel.Beta,(_,_)=>Page("[]",status)).State == "indisponivel"), "redirect and HTTP errors denied");
        Check(UpdateTransportLab.Check(true,current,UpdateChannel.Beta,(_,_)=>Page("[]",media:"text/html")).State == "indisponivel" && RunPages("{}").State == "indisponivel", "non JSON and malformed responses denied");
        Check(RunPages(new string(' ',UpdateCatalogue.MaxBytes+1)).State == "indisponivel" && RunPages(List(Enumerable.Range(1,26).Select(i=>Row($"v3.0.{i}")).ToArray())).State == "indisponivel", "page and byte budgets enforced");
        Check(RunPages(full,second,"[]").Version == "v3.0.50" && RunPages(full,second,List(Row("v3.0.51"))).State == "indisponivel", "fifty entry coverage boundary");
        Check(UpdateTransportLab.Check(true,current,UpdateChannel.Beta,(_,_)=>throw new IOException()).State == "indisponivel", "fixture transport failure unavailable");
        using var cts = new CancellationTokenSource(); bool cancelled = false; try { UpdateTransportLab.Check(true,current,UpdateChannel.Beta,(_,_)=>{cts.Cancel();return Page(List(Row(newer)));},cts.Token); } catch(OperationCanceledException) { cancelled=true; }
        Check(cancelled, "caller cancellation suppresses observation");
        Console.WriteLine("UPD-02 transport lab: 12 tests passed.");

        count = 0;
        using var signer = RSA.Create(2048); using var other = RSA.Create(2048);
        byte[] spki = signer.ExportSubjectPublicKeyInfo(), payload = Encoding.UTF8.GetBytes("inert package fixture");
        const string artifact = "SentinelCore-Portable-x64.zip";
        var now = new DateTimeOffset(2026,12,9,12,0,0,TimeSpan.Zero);
        var model = new Dictionary<string,object> { ["schema"]=1,["product"]="SentinelCore",["repository"]=UpdateCatalogue.OfficialRepository,["channel"]="beta",["version"]=newer,["platform"]="win-x64",["artifact"]=artifact,["size"]=payload.Length,["sha256"]=Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant(),["generation"]=2,["issued"]="2026-12-09T00:00:00Z",["expires"]="2026-12-10T00:00:00Z" };
        byte[] Meta(string? field = null, object? value = null) { var m = new Dictionary<string,object>(model); if(field is not null) m[field]=value!; return JsonSerializer.SerializeToUtf8Bytes(m); }
        byte[] Sign(byte[] data, RSA? key = null) => (key ?? signer).SignData(data,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
        byte[] valid = Meta(), sig = Sign(valid);
        bool Verify(byte[] data, byte[]? signature=null, byte[]? key=null, byte[]? content=null, string installed=current, string expected=newer, UpdateChannel channel=UpdateChannel.Beta, long generation=1, DateTimeOffset? time=null, CancellationToken token=default)
        { using var stream = new MemoryStream(content ?? payload); return UpdateManifestLab.Verify(data,signature ?? Sign(data),key ?? spki,installed,expected,channel,artifact,generation,time ?? now,stream,token); }
        Check(Verify(valid,sig), "trusted signed exact manifest and package");
        Check(!Verify(valid,Sign(valid,other)) && !Verify(valid,sig,other.ExportSubjectPublicKeyInfo()), "wrong signer and trust anchor denied");
        Check(!Verify(Meta("generation",3),sig) && !Verify(valid,sig[..255]), "altered manifest and signature denied");
        Check(!Verify(Meta("extra",true)) && !Verify(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(valid).Replace("{","{\"schema\":1,"))) && !Verify(Meta("schema",2)), "closed schema and duplicates denied");
        Check(!Verify(Meta("product","Other")) && !Verify(Meta("repository","Other/Repo")) && !Verify(Meta("platform","win-arm64")) && !Verify(Meta("artifact","../payload.exe")), "product origin platform and artifact bound");
        Check(!Verify(valid,channel:UpdateChannel.Stable) && !Verify(valid,installed:newer) && !Verify(valid,expected:"v2.1.0-beta.3") && !Verify(Meta("channel","stable")), "version channel and downgrade bound");
        Check(!Verify(valid,generation:2) && !Verify(valid,generation:3) && !Verify(valid,generation:-1), "generation watermark required");
        Check(!Verify(valid,time:now.AddDays(1)) && !Verify(valid,time:now.AddDays(-1)) && !Verify(Meta("expires","2027-01-10T00:00:00Z")), "expiry future issue and lifetime denied");
        var tampered = (byte[])payload.Clone(); tampered[0]^=1;
        Check(!Verify(valid,content:tampered) && !Verify(valid,content:payload[..^1]), "package digest and length bound");
        Check(!Verify(Meta("size",0)) && !Verify(Meta("size",(long)UpdateManifestLab.MaxPackageBytes+1)) && !Verify(Meta("sha256","not a digest")), "package budget and digest syntax denied");
        Check(!Verify(new byte[UpdateManifestLab.MaxManifestBytes+1]) && !Verify(valid,sig,spki.Concat(new byte[]{0}).ToArray()), "manifest and key encoding bounds");
        cancelled=false; try { Verify(valid,token:cts.Token); } catch(OperationCanceledException) { cancelled=true; }
        Check(cancelled, "cancelled verification cannot succeed");
        Console.WriteLine("UPD-03 manifest lab: 12 tests passed.");
    }
}
