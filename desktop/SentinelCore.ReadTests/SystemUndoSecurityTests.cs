using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-62 fixtures only: forged/tampered system-quarantine manifests in
// disposable roots. No real ProgramData/Windows paths are touched and
// ACL verification is bypassed here (it needs an elevated Windows run);
// manifest revalidation is what these checks prove.
internal static class SystemUndoSecurityTests
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll",
        CharSet = System.Runtime.InteropServices.CharSet.Unicode,
        ExactSpelling = true, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(
        System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool CreateHardLinkW(string newName,
        string existingName, IntPtr security);

    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-62 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/16 {label}");
    }

    internal static void Run()
    {
        var baseDir = Path.Combine(Path.GetTempPath(),
            "sc-desk62-" + Guid.NewGuid().ToString("N"));
        var windows = Path.Combine(baseDir, "Windows");
        var quarantine = Path.Combine(baseDir, "ProgramData", "SentinelCore",
            "QuarentenaSistema");
        var roots = new Dictionary<string, string>
        {
            ["windows"] = windows,
            ["programdata"] = Path.Combine(baseDir, "ProgramData"),
            ["local"] = Path.Combine(baseDir, "Local"),
        };
        string Session(string id, int schema, string category, string name,
            byte[] content, string? shaOverride = null, string baseKind = "windows")
        {
            var dir = Path.Combine(quarantine, id);
            var stored = Path.Combine(dir, category, name);
            Directory.CreateDirectory(Path.GetDirectoryName(stored)!);
            File.WriteAllBytes(stored, content);
            var sha = shaOverride ?? Convert.ToHexString(
                SHA256.HashData(content)).ToLowerInvariant();
            var manifest = new
            {
                schema, sessionId = id, scope = "deep-system-known-caches",
                reversible = true,
                moved = new[] { new { category, name, bytes = content.Length,
                    baseKind, sha256 = sha } }
            };
            File.WriteAllText(Path.Combine(dir, "manifesto.json"),
                JsonSerializer.Serialize(manifest), new UTF8Encoding(false));
            return id;
        }
        DeepUndoResult Undo(string id) => DeepCleanup.UndoSystem(roots,
            quarantine, id, CancellationToken.None, verifyAcl: false);
        try
        {
            Directory.CreateDirectory(Path.Combine(windows, "Temp"));
            Directory.CreateDirectory(Path.Combine(windows, "System32"));
            var payload = new byte[] { 1, 2, 3, 4 };

            var forged = Session("system-forged1", 2, "temp-windows",
                Path.Combine("System32", "evil.dll"), payload);
            Check(!Undo(forged).Accepted &&
                  !File.Exists(Path.Combine(windows, "System32", "evil.dll")),
                "forged system session dll outside category refused");

            var blocked = Session("system-forged2", 2, "temp-windows",
                Path.Combine("Temp", "evil.dll"), payload);
            Check(!Undo(blocked).Accepted &&
                  !File.Exists(Path.Combine(windows, "Temp", "evil.dll")),
                "blocked executable extension inside category refused");

            var wrongExt = Session("system-forged3", 2, "temp-windows",
                Path.Combine("Temp", "nota.txt"), payload);
            Check(!Undo(wrongExt).Accepted &&
                  !File.Exists(Path.Combine(windows, "Temp", "nota.txt")),
                "extension outside category allow list refused");

            var legacy = Session("system-legacy1", 1, "temp-windows",
                Path.Combine("Temp", "velho.log"), payload);
            Check(!Undo(legacy).Accepted &&
                  !File.Exists(Path.Combine(windows, "Temp", "velho.log")),
                "legacy unsigned system manifest refused elevated undo");

            var tampered = Session("system-tampered", 2, "temp-windows",
                Path.Combine("Temp", "adulterado.log"), payload,
                shaOverride: new string('0', 64));
            Check(!Undo(tampered).Accepted &&
                  !File.Exists(Path.Combine(windows, "Temp", "adulterado.log")),
                "tampered quarantined content hash mismatch refused");

            var wrongBase = Session("system-forged4", 2, "temp-windows",
                Path.Combine("Temp", "base.log"), payload,
                baseKind: "programdata");
            Check(!Undo(wrongBase).Accepted &&
                  !File.Exists(Path.Combine(baseDir, "ProgramData", "Temp",
                      "base.log")),
                "base kind mismatch with category refused");

            var valid = Session("system-valid1", 2, "temp-windows",
                Path.Combine("Temp", "ok.log"), payload);
            var restored = Undo(valid);
            Check(restored.Accepted && restored.Restored == 1 &&
                  File.Exists(Path.Combine(windows, "Temp", "ok.log")),
                "valid schema2 system session restores inside category");

            var package = Session("system-forged5", 2, "windows-update",
                Path.Combine("SoftwareDistribution", "Download", "evil.msix"),
                payload);
            Check(!Undo(package).Accepted &&
                  !File.Exists(Path.Combine(windows, "SoftwareDistribution",
                      "Download", "evil.msix")),
                "installer package extension inside open category refused");

            var noExt = Session("system-forged6", 2, "windows-update",
                Path.Combine("SoftwareDistribution", "Download", "semext"),
                payload);
            Check(!Undo(noExt).Accepted &&
                  !File.Exists(Path.Combine(windows, "SoftwareDistribution",
                      "Download", "semext")),
                "extensionless file inside open category refused");

            var ads = Session("system-forged7", 2, "temp-windows",
                Path.Combine("Temp", "fluxo.log:oculto"), payload);
            Check(!Undo(ads).Accepted,
                "alternate data stream name refused");

            var junctionTarget = Path.Combine(baseDir, "junction-target");
            var junctionLink = Path.Combine(baseDir, "junction-link");
            Directory.CreateDirectory(junctionTarget);
            var ownerBefore = new DirectoryInfo(junctionTarget)
                .GetAccessControl().GetOwner(typeof(SecurityIdentifier));
            using (var mklink = Process.Start(new ProcessStartInfo("cmd.exe",
                       $"/c mklink /J \"{junctionLink}\" \"{junctionTarget}\"")
                   { UseShellExecute = false, CreateNoWindow = true,
                     RedirectStandardOutput = true,
                     RedirectStandardError = true }))
            {
                mklink!.WaitForExit();
                if (mklink.ExitCode != 0)
                    throw new InvalidOperationException(
                        "junction fixture could not be created");
            }
            var ownerAfter = new DirectoryInfo(junctionTarget)
                .GetAccessControl().GetOwner(typeof(SecurityIdentifier));
            Check(DeepCleanup.HasReparseComponent(junctionLink) &&
                  !DeepCleanup.HardenDirectory(junctionLink) &&
                  Equals(ownerBefore, ownerAfter),
                "junction component hardening refused target untouched");
            Directory.Delete(junctionLink);

            var userQuarantine = Path.Combine(baseDir, "QuarentenaUsuario");
            var userDir = Path.Combine(userQuarantine, "deep-forged");
            var userStored = Path.Combine(userDir, "npm",
                Path.Combine("Startup", "evil.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(userStored)!);
            File.WriteAllBytes(userStored, payload);
            File.WriteAllText(Path.Combine(userDir, "manifesto.json"),
                JsonSerializer.Serialize(new
                {
                    schema = 2, sessionId = "deep-forged",
                    scope = "deep-user-known-caches", reversible = true,
                    moved = new[] { new { category = "npm",
                        name = Path.Combine("Startup", "evil.exe"),
                        bytes = payload.Length, baseKind = "local",
                        sha256 = Convert.ToHexString(
                            SHA256.HashData(payload)).ToLowerInvariant() } }
                }), new UTF8Encoding(false));
            var extra = Session("system-extra1", 2, "temp-windows",
                Path.Combine("Temp", "extra.log"), payload);
            File.WriteAllBytes(Path.Combine(quarantine, extra,
                "plantado.log"), payload);
            Check(!Undo(extra).Accepted &&
                  !File.Exists(Path.Combine(windows, "Temp", "extra.log")),
                "extra stored file inventory mismatch refused");

            var hardlinked = Session("system-hardlink", 2, "temp-windows",
                Path.Combine("Temp", "link.log"), payload);
            var storedLink = Path.Combine(quarantine, hardlinked,
                "temp-windows", "Temp", "link.log");
            var secondName = Path.Combine(baseDir, "segundo-nome.log");
            if (!CreateHardLinkW(secondName, storedLink, IntPtr.Zero))
                throw new InvalidOperationException(
                    "hardlink fixture could not be created");
            Check(!Undo(hardlinked).Accepted &&
                  File.Exists(secondName),
                "hardlinked stored file refused shared object untouched");

            Check(!DeepCleanup.ValidSystemSessionId("system-forged1") &&
                  !DeepCleanup.ValidSystemSessionId(
                      "system-20261228120000-abcdef:ads") &&
                  DeepCleanup.ValidSystemSessionId(
                      "system-20261228120000-" +
                      "0123456789abcdef0123456789abcdef") &&
                  DeepCleanup.LaunchSystemUndoElevated("system-x").State ==
                      "sessao-invalida",
                "system session id closed format enforced");

            DirectorySecurity ExactSecurity(bool includeSystem)
            {
                var security = new DirectorySecurity();
                security.SetOwner(new SecurityIdentifier(
                    WellKnownSidType.BuiltinAdministratorsSid, null));
                security.SetAccessRuleProtection(true, false);
                const InheritanceFlags inherit =
                    InheritanceFlags.ContainerInherit |
                    InheritanceFlags.ObjectInherit;
                security.AddAccessRule(new FileSystemAccessRule(
                    new SecurityIdentifier(
                        WellKnownSidType.BuiltinAdministratorsSid, null),
                    FileSystemRights.FullControl, inherit,
                    PropagationFlags.None, AccessControlType.Allow));
                if (includeSystem)
                    security.AddAccessRule(new FileSystemAccessRule(
                        new SecurityIdentifier(
                            WellKnownSidType.LocalSystemSid, null),
                        FileSystemRights.FullControl, inherit,
                        PropagationFlags.None, AccessControlType.Allow));
                security.AddAccessRule(new FileSystemAccessRule(
                    new SecurityIdentifier(
                        WellKnownSidType.BuiltinUsersSid, null),
                    FileSystemRights.ReadAndExecute, inherit,
                    PropagationFlags.None, AccessControlType.Allow));
                return security;
            }
            var exact = new RawSecurityDescriptor(
                ExactSecurity(true).GetSecurityDescriptorBinaryForm(), 0);
            var missing = new RawSecurityDescriptor(
                ExactSecurity(false).GetSecurityDescriptorBinaryForm(), 0);
            Check(DeepCleanup.DescriptorIsProtected(exact, true) &&
                  !DeepCleanup.DescriptorIsProtected(missing, true) &&
                  !DeepCleanup.DescriptorIsProtected(null, true),
                "protected acl exact three ace policy enforced");

            var userUndo = DeepCleanup.Undo(roots, userQuarantine,
                "deep-forged", CancellationToken.None);
            Check(userUndo.Restored == 0 &&
                  !File.Exists(Path.Combine(baseDir, "Local", "Startup",
                      "evil.exe")),
                "forged user session executable outside cache refused");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
        Console.WriteLine(
            "DESK-62 system undo security: 16 tests passed.");
    }
}
