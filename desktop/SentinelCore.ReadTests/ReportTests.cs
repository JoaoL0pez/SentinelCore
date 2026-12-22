using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class ReportTests
{
    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++n:00}/10 {label}"); }
        var now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        const string secret = "fixture-private-<script>";
        var diagnosis = new ReadDiagnosisResult(1, now, "parcial", "critico", [new("CPU-001",secret,"saudavel",0,"%",secret),new("DISK-001",secret,"critico",0,"%",secret)]);
        var env = new EnvironmentDiagnosis(1,now,"parcial",[new("SVC-001",secret,"atencao",secret,secret)]);
        var hw = new HardwareSnapshot(1,now,secret,secret,secret,secret,secret,secret,secret,secret,secret,secret,true,1024,[new(secret,2,4)],[new("C:",100,0)]);
        var sw = new SoftwareSnapshot(1,now,[new("machine64","consultada"),new("user","indisponivel")],[new(secret,secret,secret,secret,"machine64")]);
        var ev = new EventSnapshot(1,now,now.AddDays(-7),[new("System","parcial"),new("Application","consultada")],[new("System",41,1,secret,now,secret),new("Application",1,2,secret,now,secret)]);
        var st = new StartupSnapshot(1,now,[new("user","consultada")],[new(secret,"user","desconhecido")]);
        var net = new NetworkDetailsSnapshot(1,now,"parcial",true,[new(secret,secret,"ativa","ABCDEF",true,["192.0.2.10"],["192.0.2.1"],["192.0.2.53"])]);
        ReportSnapshot Make(ReadDiagnosisResult? d = null, EnvironmentDiagnosis? e = null, HardwareSnapshot? h = null, SoftwareSnapshot? s = null, EventSnapshot? v = null, StartupSnapshot? t = null, NetworkDetailsSnapshot? k = null) =>
            ReadReport.Create(now,d,e,null,null,h,"timeout",s,"unavailable",v,null,t,null,k,null);
        var report = Make(diagnosis,env,hw,sw,ev,st,net);
        Check(report.Schema == 1 && report.IdColeta != Guid.Empty && report.ConsolidadoUtc == now && report.Regras.Length == 14 && report.Regras.Select(x=>x.Id).Distinct().Count()==14 && report.IdColeta != Make().IdColeta, "versioned report and fixed rule catalog");
        Check(report.RegrasConhecidas == 3 && report.Regras[0].Percentual == 0 && report.Regras[2].Estado == "critico" && report.Regras[1].Estado == "desconhecido", "known zero and missing rules remain distinct");
        var missing = Make();
        Check(missing.RegrasConhecidas==0 && missing.Regras.All(x=>x.Estado=="desconhecido" && x.Percentual is null) && missing.Secoes[0].Estado=="timeout" && missing.Secoes.All(x=>x.Metricas.All(m=>m.Valor is null)), "unavailable collections never zero or healthy");
        Check(report.Secoes[0].Metricas[0].Valor==1024 && report.Secoes[1].Estado=="parcial" && report.Secoes[1].Metricas[0].Valor==1 && report.Secoes[2].Metricas.Select(x=>x.Valor).SequenceEqual(new ulong?[]{1,1,0}) && report.Secoes[3].Metricas[2].Valor==1 && report.Secoes[4].Metricas[0].Valor==1, "aggregate inventory and partial coverage");
        var empty = Make(s:new(1,now,[new("user","consultada")],[]));
        var denied = Make(s:new(1,now,[new("user","indisponivel")],[]));
        Check(empty.Secoes[1].Metricas[0].Valor==0 && denied.Secoes[1].Metricas[0].Valor is null, "known empty distinct from denied source");
        var duplicate = Make(diagnosis with { Itens = [diagnosis.Itens[0], diagnosis.Itens[0]] });
        Check(duplicate.Regras[0].Estado=="desconhecido" && duplicate.Regras[0].Percentual is null, "duplicate rule evidence rejected");
        string json = ReadReport.Json(report), html = ReadReport.Html(report);
        Check(!json.Contains("fixture-private") && !html.Contains("fixture-private") && !json.Contains("192.0.2.") && !html.Contains("192.0.2.") && !json.Contains("ABCDEF") && !html.Contains("ABCDEF"), "private raw metadata never exported");
        var parsed = JsonSerializer.Deserialize<ReportSnapshot>(json)!;
        Check(parsed.IdColeta==report.IdColeta && parsed.Regras.Length==14 && html.Contains("3/14") && html.Contains("Content-Security-Policy") && !html.Contains("<script") && ReadReport.Html(report with { Escopo="<script>" }).Contains("&lt;script&gt;"), "JSON roundtrip and inert encoded HTML");
        string dir = Path.Combine(Path.GetTempPath(),"SentinelCore-report-test-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var file=Path.Combine(dir,"fixture.json"); var page=Path.Combine(dir,"fixture.html");
            ReadReport.SaveNew(file,false,report); ReadReport.SaveNew(page,true,report);
            Check(File.ReadAllText(file)==json && File.ReadAllText(page)==html && Directory.GetFiles(dir).Length==2, "explicit export creates only requested files");
            bool overwriteDenied=false, extensionDenied=false;
            try { ReadReport.SaveNew(file,false,missing); } catch(IOException) { overwriteDenied=true; }
            try { ReadReport.SaveNew(Path.Combine(dir,"wrong.txt"),false,report); } catch(IOException) { extensionDenied=true; }
            Check(overwriteDenied && extensionDenied && File.ReadAllText(file)==json && Directory.GetFiles(dir).Length==2, "existing files preserved and wrong extension denied");
        }
        finally { Directory.Delete(dir,true); }
        Console.WriteLine("DESK-05D reports: 10 tests passed.");
    }
}
