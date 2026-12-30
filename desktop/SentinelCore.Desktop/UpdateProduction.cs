using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SentinelCore.Desktop;

// DESK-26: atualizador real via GitHub Releases, somente por gesto
// explicito do usuario (consentimento em duas etapas na janela).
// Origem fixa compilada; URLs da resposta so sao aceitas se apontarem
// para o repositorio oficial. Sem downgrade: so versao estritamente
// maior que a instalada. Download conferido por SHA-256 contra o
// SHA256SUMS.txt e o digest do asset da propria release; divergencia
// apaga o parcial e nada e executado. Sem token, sem telemetria.
internal sealed record UpdateCandidate(string Version, string SetupName, string SetupUrl,
    long SetupSize, string? SetupDigest, string SumsUrl, string Notes);

// Instalador baixado e conferido; o hash esperado viaja junto para
// re-conferencia imediatamente antes da execucao (anti-troca TOCTOU).
internal sealed record VerifiedSetup(string Path, string Sha256, long Size);

internal static class UpdateProduction
{
    internal const long MaxSetupBytes = 256L * 1024 * 1024;
    // AUD-40 (DESK-67): sem timeout total do download (link lento mas
    // progredindo nao falha aos 5 min); o limite e de inatividade por
    // leitura e de espera pelos cabecalhos.
    internal const int InactivityTimeoutSeconds = 60;
    internal const int HeaderTimeoutSeconds = 60;
    private static readonly Regex Sha256Pattern = new(@"\A[0-9a-f]{64}\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    // Versao instalada: manifesto do pacote ao lado do executavel
    // (public_version) ou versao informacional beta do build de release.
    // Build de desenvolvimento (1.0.0+hash) nao e versao publica.
    internal static string? InstalledVersion(string? manifestJson, string? informational)
    {
        if (!string.IsNullOrWhiteSpace(manifestJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(manifestJson);
                if (doc.RootElement.TryGetProperty("public_version", out var v) &&
                    v.ValueKind == JsonValueKind.String &&
                    UpdateVersion.TryParse(v.GetString(), out var parsed))
                    return parsed.ToString();
            }
            catch (JsonException) { /* manifesto ilegivel: tenta o assembly */ }
        }
        if (!string.IsNullOrWhiteSpace(informational))
        {
            var hasBuildMetadata = informational.Contains('+');
            var candidate = "v" + informational.Split('+')[0].Trim();
            // Prerelease de release e aceita; estavel so sem metadado de
            // build (build de desenvolvimento 1.0.0+hash nunca e publica).
            if (UpdateVersion.TryParse(candidate, out var parsed) &&
                (parsed.Beta.HasValue || !hasBuildMetadata))
                return parsed.ToString();
        }
        return null;
    }

    internal static string? InstalledVersionHere()
    {
        string? manifest = null;
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "MANIFESTO.json");
            if (File.Exists(path) && new FileInfo(path).Length <= 1024 * 1024)
                manifest = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        var informational = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return InstalledVersion(manifest, informational);
    }

    // Escolhe a maior release publicada estritamente mais nova que a
    // instalada, com instalador e SHA256SUMS.txt oficiais. Qualquer
    // ambiguidade (duplicado, asset fora do padrao, URL estranha)
    // torna o resultado indisponivel, nunca um palpite.
    internal static UpdateCandidate? SelectCandidate(ReadOnlyMemory<byte> releasesJson, string installed,
        string? anchor = null)
    {
        // Ancora anti-replay: piso monotono (maior versao ja instalada
        // nesta maquina). Ancora ilegivel = recusar, nunca ignorar.
        UpdateVersion? floor = null;
        if (anchor is not null)
        {
            if (!UpdateVersion.TryParse(anchor, out var parsedAnchor)) return null;
            floor = parsedAnchor;
        }
        if (!UpdateVersion.TryParse(installed, out var current) ||
            releasesJson.Length == 0 || releasesJson.Length > 1024 * 1024) return null;
        try
        {
            using var doc = JsonDocument.Parse(releasesJson, new JsonDocumentOptions { MaxDepth = 32 });
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
            UpdateCandidate? best = null;
            var seen = new HashSet<UpdateVersion>();
            foreach (var row in doc.RootElement.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Object) return null;
                if (!Bool(row, "draft", out var draft) || !Bool(row, "prerelease", out var pre)) return null;
                if (draft) continue;
                if (!Str(row, "tag_name", out var tag) || !UpdateVersion.TryParse(tag, out var version) ||
                    pre != version.Beta.HasValue || !seen.Add(version)) return null;
                if (version.CompareTo(current) <= 0) continue; // sem downgrade nem reinstalacao
                if (floor is UpdateVersion f && version.CompareTo(f) <= 0) continue; // anti-replay
                // Canal: instalada estavel so recebe estavel; prerelease
                // pode subir para prerelease maior ou para a estavel.
                if (!current.Beta.HasValue && version.Beta.HasValue) continue;
                if (best is not null && UpdateVersion.TryParse(best.Version, out var bestVersion) &&
                    version.CompareTo(bestVersion) <= 0) continue;
                var setupName = $"SentinelCore-{tag}-Setup-PerUser.exe";
                string? setupUrl = null, sumsUrl = null, digest = null;
                long setupSize = 0;
                if (!row.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
                    return null;
                foreach (var asset in assets.EnumerateArray())
                {
                    if (!Str(asset, "name", out var name) || !Str(asset, "browser_download_url", out var url))
                        return null;
                    var expectedPrefix = $"https://github.com/{UpdateCatalogue.OfficialRepository}/releases/download/{tag}/";
                    if (name == setupName)
                    {
                        if (setupUrl is not null || url != expectedPrefix + setupName) return null;
                        if (!asset.TryGetProperty("size", out var size) || !size.TryGetInt64(out setupSize) ||
                            setupSize <= 0 || setupSize > MaxSetupBytes) return null;
                        setupUrl = url;
                        if (asset.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String)
                        {
                            var raw = d.GetString() ?? "";
                            if (!raw.StartsWith("sha256:", StringComparison.Ordinal) ||
                                !Sha256Pattern.IsMatch(raw[7..])) return null;
                            digest = raw[7..];
                        }
                    }
                    else if (name == "SHA256SUMS.txt")
                    {
                        if (sumsUrl is not null || url != expectedPrefix + "SHA256SUMS.txt") return null;
                        sumsUrl = url;
                    }
                }
                if (setupUrl is null || sumsUrl is null) continue; // release incompleta nao e candidata
                var notes = Str(row, "body", out var body) ? body : "";
                best = new UpdateCandidate(tag, setupName, setupUrl, setupSize, digest, sumsUrl,
                    notes.Length > 1200 ? notes[..1200] : notes);
            }
            return best;
        }
        catch (JsonException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    internal static string? ExpectedHash(string sumsText, string setupName)
    {
        string? found = null;
        foreach (var line in sumsText.Split('\n'))
        {
            var parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) continue;
            var name = parts[1].TrimStart('*');
            if (name != setupName) continue;
            var hash = parts[0].ToLowerInvariant();
            if (!Sha256Pattern.IsMatch(hash) || found is not null) return null;
            found = hash;
        }
        return found;
    }

    private static bool Bool(JsonElement row, string name, out bool value)
    {
        value = false;
        if (!row.TryGetProperty(name, out var p) || p.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            return false;
        value = p.GetBoolean();
        return true;
    }

    private static bool Str(JsonElement row, string name, out string value)
    {
        value = "";
        if (!row.TryGetProperty(name, out var p) || p.ValueKind != JsonValueKind.String) return false;
        value = p.GetString() ?? "";
        return true;
    }

    private static HttpClient Client(bool redirects)
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = redirects,
            AutomaticDecompression = DecompressionMethods.None,
            UseCookies = false,
            Credentials = null,
            DefaultProxyCredentials = null,
            PreAuthenticate = false,
            UseProxy = true,
            ConnectTimeout = TimeSpan.FromSeconds(10),
            MaxResponseHeadersLength = 32
            // Validacao TLS do sistema, sem override.
        };
        // Timeout total desligado: quem limita e a inatividade por
        // leitura (AUD-40) e o cancelamento do usuario/janela.
        var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("SentinelCore-Updater/1.0");
        return client;
    }

    internal static string AnchorPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SentinelCore", "atualizador-ancora.txt");

    internal static string? LoadAnchor(string path)
    {
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length > 128) return null;
            var text = File.ReadAllText(path).Trim();
            return UpdateVersion.TryParse(text, out var v) ? v.ToString() : "invalida";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return "invalida"; }
    }

    // Grava o piso somente se maior que o atual (monotono); escrita
    // atomica por temporario + move. Falha de escrita nao bloqueia a
    // consulta, mas a ancora existente continua valendo.
    internal static void RecordAnchor(string path, string version)
    {
        if (!UpdateVersion.TryParse(version, out var v)) return;
        var existing = LoadAnchor(path);
        if (existing is not null && UpdateVersion.TryParse(existing, out var old) &&
            old.CompareTo(v) >= 0) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + ".tmp";
            File.WriteAllText(temp, v.ToString());
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    internal static async Task<UpdateCandidate?> CheckAsync(string installed, CancellationToken token)
    {
        var anchor = LoadAnchor(AnchorPath());
        RecordAnchor(AnchorPath(), installed);
        using var client = Client(redirects: false);
        var uri = new Uri($"https://api.github.com/repos/{UpdateCatalogue.OfficialRepository}/releases?per_page=25&page=1");
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(HeaderTimeoutSeconds));
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        { return null; } // cabecalhos nao chegaram: indisponivel, sem conclusao
        using var _response = response;
        if (response.StatusCode != HttpStatusCode.OK) return null;
        var bytes = await ReadBoundedAsync(response, 1024 * 1024, token).ConfigureAwait(false);
        return bytes is null ? null : SelectCandidate(bytes, installed, anchor);
    }

    // Baixa instalador + SHA256SUMS, confere tamanho e SHA-256 (sums e
    // digest do asset quando presente). Devolve o caminho verificado
    // ou null; parcial divergente e apagado e nada e executado aqui.
    internal static async Task<VerifiedSetup?> DownloadVerifiedAsync(UpdateCandidate candidate,
        string destinationDirectory, CancellationToken token, IProgress<long>? progress = null)
    {
        Directory.CreateDirectory(destinationDirectory);
        using var client = Client(redirects: true);
        var sumsBytes = await DownloadBoundedAsync(client, candidate.SumsUrl, 64 * 1024, token)
            .ConfigureAwait(false);
        if (sumsBytes is null) return null;
        var expected = ExpectedHash(Encoding.UTF8.GetString(sumsBytes), candidate.SetupName);
        if (expected is null) return null;
        if (candidate.SetupDigest is not null && candidate.SetupDigest != expected) return null;

        var partial = Path.Combine(destinationDirectory, candidate.SetupName + ".part");
        var final = Path.Combine(destinationDirectory, candidate.SetupName);
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromSeconds(HeaderTimeoutSeconds));
            HttpResponseMessage response;
            try
            {
                response = await client.GetAsync(candidate.SetupUrl,
                    HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            { return null; } // cabecalhos nao chegaram: nada baixado nem executado
            using var _response = response;
            if (response.StatusCode != HttpStatusCode.OK || !FinalHostAllowed(response)) return null;
            var refused = false;
            long total = 0;
            await using (var source = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false))
            await using (var target = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[81920];
                while (true)
                {
                    int read;
                    using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
                    idle.CancelAfter(TimeSpan.FromSeconds(InactivityTimeoutSeconds));
                    try { read = await source.ReadAsync(buffer, idle.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested)
                    { refused = true; break; } // parado sem progresso: recusa e apaga o parcial
                    if (read <= 0) break;
                    total += read;
                    if (total > MaxSetupBytes) { refused = true; break; }
                    await target.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
                    progress?.Report(total);
                }
                if (total != candidate.SetupSize) refused = true;
            }
            // Parcial so e apagado depois de fechar os streams (apagar
            // com o arquivo aberto falhava em silencio e ele ficava).
            if (refused) return Cleanup(partial);
            string actual;
            await using (var stream = File.OpenRead(partial))
                actual = Convert.ToHexString(await SHA256.HashDataAsync(stream, token).ConfigureAwait(false))
                    .ToLowerInvariant();
            if (actual != expected) return Cleanup(partial);
            File.Move(partial, final, overwrite: true);
            PruneOldSetups(destinationDirectory);
            return new VerifiedSetup(final, expected, candidate.SetupSize);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
        {
            Cleanup(partial);
            if (ex is OperationCanceledException) throw;
            return null;
        }
    }

    // Re-conferencia imediatamente antes de executar: tamanho e
    // SHA-256 de novo. Divergencia apaga o arquivo e recusa.
    internal static bool ReverifySetup(VerifiedSetup setup)
    {
        try
        {
            var info = new FileInfo(setup.Path);
            if (!info.Exists || info.Length != setup.Size) { Cleanup(setup.Path); return false; }
            string actual;
            using (var stream = File.OpenRead(setup.Path))
                actual = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
            if (actual != setup.Sha256) { Cleanup(setup.Path); return false; }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    // AUD-40: retencao de 1 instalador. So pastas de versao fechada
    // (vX.Y.Z[-beta.N|-rc.N]) diretamente sob .../SentinelCore/
    // Atualizacoes, diferentes da atual; apaga apenas o instalador
    // oficial e o parcial .part conhecidos, e a pasta so se esvaziar.
    // Qualquer outra coisa e preservada; falha nao bloqueia o fluxo.
    internal static void PruneOldSetups(string currentDirectory)
    {
        try
        {
            var current = new DirectoryInfo(currentDirectory);
            var root = current.Parent;
            if (root is null || root.Name != "Atualizacoes" ||
                !UpdateVersion.TryParse(current.Name, out _)) return;
            foreach (var dir in root.EnumerateDirectories())
            {
                if (dir.Name == current.Name ||
                    (dir.Attributes & FileAttributes.ReparsePoint) != 0 ||
                    !UpdateVersion.TryParse(dir.Name, out _)) continue;
                foreach (var file in dir.EnumerateFiles())
                {
                    var name = file.Name;
                    var known = name == $"SentinelCore-{dir.Name}-Setup-PerUser.exe" ||
                                name == $"SentinelCore-{dir.Name}-Setup-PerUser.exe.part";
                    if (!known) continue;
                    try { file.Delete(); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
                try { dir.Delete(recursive: false); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static VerifiedSetup? Cleanup(string partial)
    {
        try { if (File.Exists(partial)) File.Delete(partial); } catch (IOException) { }
        return null;
    }

    private static bool FinalHostAllowed(HttpResponseMessage response)
    {
        var uri = response.RequestMessage?.RequestUri;
        return uri is not null && uri.Scheme == Uri.UriSchemeHttps &&
            (uri.Host == "github.com" || uri.Host.EndsWith(".githubusercontent.com", StringComparison.Ordinal));
    }

    private static async Task<byte[]?> DownloadBoundedAsync(HttpClient client, string url, int limit,
        CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(HeaderTimeoutSeconds));
        HttpResponseMessage response;
        try
        {
            response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, deadline.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        { return null; }
        using var _response = response;
        if (response.StatusCode != HttpStatusCode.OK || !FinalHostAllowed(response)) return null;
        return await ReadBoundedAsync(response, limit, token).ConfigureAwait(false);
    }

    private static async Task<byte[]?> ReadBoundedAsync(HttpResponseMessage response, int limit,
        CancellationToken token)
    {
        await using var source = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var result = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            int read;
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
            idle.CancelAfter(TimeSpan.FromSeconds(InactivityTimeoutSeconds));
            try { read = await source.ReadAsync(buffer, idle.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            { return null; } // parado sem progresso: indisponivel
            if (read <= 0) break;
            if (result.Length + read > limit) return null;
            result.Write(buffer, 0, read);
        }
        return result.ToArray();
    }
}
