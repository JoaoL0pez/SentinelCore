<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="desktop/SentinelCore.Desktop/Assets/readme-escuro.png">
  <img alt="SentinelCore — faceted cube inside a cyan hexagon, with a glowing diamond and turquoise orbit" src="desktop/SentinelCore.Desktop/Assets/readme-claro.png" width="640">
</picture>

**Understand your PC. Maintain it with confidence and control.**

Diagnostics, maintenance, optimization and complementary security for Windows.

Local by default, without an account or telemetry; actions require confirmation.

[**Download SentinelCore — v0.1.0-rc.7**](https://github.com/JoaoL0pez/SentinelCore/releases/tag/v0.1.0-rc.7) · [Installation](#download) · [Português](README.md)

Windows 10 / 11 · x64 · [Apache-2.0](LICENSE)

</div>

> [!IMPORTANT]
> **Release candidate (RC7)** — not yet stable or code-signed.
> Check the release SHA-256 before running. **Does not replace Microsoft Defender.**
> [Release history](CHANGELOG.md).

## Explore SentinelCore

| Diagnostics | Maintenance | Complementary security |
| :--- | :--- | :--- |
| Check CPU, RAM, disk, network and Windows conditions. | Review cleanup estimates, startup recommendations and guided repairs. | Inspect files and Windows protections within declared limits. |

**You stay in control:** local diagnostics, history, reviewed actions, quarantine and undo where supported.
The interface is currently in Brazilian Portuguese; the [Portuguese README](README.md) is the full documentation and prevails if the two differ.

## Download

| Option | Use case |
| :--- | :--- |
| [Per-user installer](https://github.com/JoaoL0pez/SentinelCore/releases/tag/v0.1.0-rc.7) | Recommended. Select `SentinelCore-v0.1.0-rc.7-Setup-PerUser.exe` in the official release. |
| [Portable ZIP](https://github.com/JoaoL0pez/SentinelCore/releases/tag/v0.1.0-rc.7) | Extract the entire archive and run the executable inside. |

**Requirements:** Windows 10/11 64-bit and Microsoft Edge WebView2 Runtime.
Check your download against the same release's `SHA256SUMS.txt` before running it
using `Get-FileHash` in PowerShell. Installation is per-user, without elevation.

## What it does — and what it does not

Works today: PC health and security check in plain language with technical
detail one click away; reversible cleanup (quick and deep, staged, always
into a quarantine you can restore from); disk-space analyzer (review only);
smart startup recommendations with reversible per-user disabling; guided
repairs from a closed catalog, each confirmed beforehand and logged; file
scanning with declared limits (local signatures and rules, optional
Downloads monitoring, optional scheduled scans, Explorer context menu,
manageable quarantine, optional versioned anti-ransomware backup, local URL
and e-mail/attachment checks); local action history exportable to JSON/CSV;
optional report-only scheduled maintenance (never cleans automatically);
GitHub updater that runs only on your click, verifies hashes and refuses
downgrades.

Honest limits: **this is not a complete antivirus and does not replace
Microsoft Defender** — run both. Optional real-time monitoring is **off by
default, partial, and does not intercept program execution**. The signature
feed is still small, so "no findings" never means "guaranteed clean". It is
not a resident service or a web panel.

## Security and privacy

No telemetry, no account, no tracking; diagnostics, history and settings
stay on your computer. Nothing leaves the machine without an explicit
action: the updater checks official GitHub releases when you click; the
signed signature feed is fetched from official releases (invalid signatures
are refused); file reputation runs only on request for a specific file and
sends **only its SHA-256** — never the file, its name or its path. Actions
ask for confirmation first; elevation (UAC) appears only for system-area
steps.

## Code signing policy

Binaries are **not yet code-signed**; Windows SmartScreen may warn on first
run. Check the `SHA256SUMS.txt` published with each release before
executing any download; if it came from the official Releases page and
the hash matches, choose **More info → Run anyway**. Do not disable
SmartScreen or bypass corporate policy. An application for free code signing through
the SignPath Foundation was submitted on 2026-12-25 and is awaiting a
response; nothing is signed yet (see `docs/ASSINATURA_SIGNPATH.md`). Once
approved, this section will state: "Free code signing provided by
SignPath.io, certificate by SignPath Foundation". Code signing identifies
the publisher; it does not by itself prove that software is safe.

## Documentation

[Roadmap](ROADMAP.md) · [Architecture](docs/ARQUITETURA.md) · [Changelog](CHANGELOG.md) · [Technical guide (Portuguese)](docs/GUIA_DO_TECNICO.md)

## License and credits

Apache-2.0 ([`LICENSE`](LICENSE), [`NOTICE`](NOTICE)). The current desktop
application is the maintainer's own development; two earlier third-party
projects consulted as idea references remain credited in
[`AUTHORS.md`](AUTHORS.md), and the provenance audit is documented in
[`docs/SEC-01A.md`](docs/SEC-01A.md). Issues and pull requests are welcome;
please read [`AGENTS.md`](AGENTS.md) first. Security flaws: do not open a
public issue with exploitable detail — open a short issue asking for a
private contact channel, without the technical detail.
