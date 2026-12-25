using System.Text;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class UpdateCatalogueTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/12 {label}"); }
        UpdateVersion V(string s) => UpdateVersion.TryParse(s, out var v) ? v : throw new Exception("invalid test version");
        string Row(string tag, bool pre = false, bool draft = false, string? body = null) => JsonSerializer.Serialize(new { tag_name=tag, prerelease=pre, draft, body });
        UpdateObservation Evaluate(string json, UpdateChannel channel = UpdateChannel.Beta, string installed = "v2.1.0-beta.1", bool complete = true, CancellationToken token = default) => UpdateCatalogue.Evaluate(Encoding.UTF8.GetBytes(json),installed,channel,complete,token);
        string List(params string[] rows) => "["+string.Join(",",rows)+"]";
        Check(V("v2.1.0-beta.10").CompareTo(V("v2.1.0-beta.2"))>0 && V("v2.1.0-rc.1").CompareTo(V("v2.1.0-beta.999999"))>0 && V("v2.1.0").CompareTo(V("v2.1.0-rc.999999"))>0 && V("v2.1.0-rc.1").ToString()=="v2.1.0-rc.1" && V("v2.2.0-beta.1").CompareTo(V("v2.1.0"))>0,"numeric version and prerelease ordering");
        Check(new[]{"2.1.0","v02.1.0","v2.1.0-beta.0","v2.1.0-beta.01","v2.1.0-rc.0","v2.1.0-alpha.1","v2.1.0+meta","v2.1.0\n","v1000000.0.0"}.All(x=>!UpdateVersion.TryParse(x,out _)),"noncanonical and unsupported tags denied");
        var catalogue=List(Row("v3.0.0-beta.1",true),Row("v2.1.0"),Row("v9.0.0",draft:true));
        Check(Evaluate(catalogue,UpdateChannel.Stable).Version=="v2.1.0" && Evaluate(catalogue).Version=="v3.0.0-beta.1","stable and beta channel selection");
        Check(Evaluate(List(Row("v2.1.0-beta.2",true),Row("v2.1.0-beta.10",true))).Version=="v2.1.0-beta.10","highest candidate independent of order");
        Check(Evaluate(List(Row("v2.1.0-beta.1",true),Row("v2.0.0"))).State=="sem_nova_versao" && Evaluate("[]",installed:"v2.1.0").State=="sem_nova_versao","equal and older versions never selected");
        Check(Evaluate(catalogue,complete:false).State=="indisponivel" && Evaluate("[]",installed:"unknown").State=="indisponivel" && Evaluate("[]",(UpdateChannel)9).State=="indisponivel","incomplete catalogue and unknown installed state");
        Check(Evaluate(List(Row("v2.1.0-beta.2"))).State=="indisponivel" && Evaluate(List(Row("v2.1.0"),Row("v2.1.0"))).State=="indisponivel","conflicting flags and duplicate versions denied");
        Check(new[]{"{}","[null]","[{\"draft\":false}]","[", "[{\"tag_name\":\"v3.0.0\",\"draft\":false,\"draft\":false,\"prerelease\":false,\"body\":null}]"}.All(x=>Evaluate(x).State=="indisponivel"),"malformed and duplicate fields denied");
        Check(Evaluate(new string(' ',UpdateCatalogue.MaxBytes+1)).State=="indisponivel" && Evaluate(List(Enumerable.Range(1,51).Select(i=>Row($"v3.0.{i}")).ToArray())).State=="indisponivel","byte and entry limits enforced");
        var note=Evaluate(List(Row("v3.0.0",body:"<script>\u202e\0\n"+new string('x',1500))));
        Check(note.Notes is { Length: <= UpdateCatalogue.MaxNotes } && note.Notes.StartsWith("<script>\n") && !note.Notes.Contains('\u202e') && !note.Notes.Contains('\0'),"bounded plain notes without control characters");
        using var cts=new CancellationTokenSource(); cts.Cancel(); bool cancelled=false; try { Evaluate(catalogue,token:cts.Token); } catch(OperationCanceledException) { cancelled=true; }
        Check(cancelled,"cancel before evaluation");
        Check(UpdatePreview.Check(0,UpdateChannel.Beta).State=="nova_versao" && UpdatePreview.Check(0,UpdateChannel.Stable).State=="sem_nova_versao" && UpdatePreview.Check(1,UpdateChannel.Beta).State=="sem_nova_versao" && UpdatePreview.Check(2,UpdateChannel.Beta).State=="indisponivel","offline fixture scenarios distinct");
        Console.WriteLine("UPD-01A/B release catalogue: 12 tests passed.");
    }
}
