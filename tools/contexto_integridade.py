"""Local fingerprints of explicitly scoped development files (no runtime data)."""
import hashlib
from pathlib import Path, PureWindowsPath
import os

GENERATED = ("StationCare.ps1", "StationCare.bat", "StationCare_Automatico.bat")
SCOPES = {"src": {".ps1", ".html", ".js", ".css"},
          "desktop": {".ps1", ".cs", ".xaml", ".csproj", ".manifest", ".js", ".html", ".json", ".svg", ".png", ".ico"},
          "tools": {".py", ".ps1"}, "tests": {".py", ".ps1", ".json", ".txt", ".csv"}}


def safe_file(root, relative):
    root = Path(root).resolve()
    p = root / relative
    if p.resolve() != p or not p.is_file():
        return None
    return p


def technical_files(root):
    root = Path(root).resolve()
    files = []
    for dirname, extensions in SCOPES.items():
        base = root / dirname
        if not base.is_dir() or base.resolve() != base:
            continue
        for current, dirs, names in os.walk(base, followlinks=False):
            here = Path(current)
            dirs[:] = sorted(d for d in dirs if not d.startswith(".") and d != "__pycache__"
                            and not (dirname == "desktop" and d in {"bin", "obj"})
                            and (here / d).resolve() == here / d)
            for name in names:
                p = here / name
                if not name.startswith(".") and p.suffix.lower() in extensions and safe_file(root, p.relative_to(root)):
                    files.append(p.relative_to(root).as_posix())
    return sorted(files)


def fingerprint(root, include_generated=False):
    root = Path(root).resolve()
    paths = technical_files(root)
    if include_generated:
        paths += list(GENERATED)
    digest = hashlib.sha256()
    for relative in sorted(paths):
        p = safe_file(root, relative)
        value = hashlib.sha256(p.read_bytes()).hexdigest() if p else "ausente"
        digest.update((relative + "\0" + value + "\n").encode("utf-8"))
    return digest.hexdigest()


DESKTOP_EXE = 'desktop/SentinelCore.Desktop/bin/Release/net10.0-windows/win-x64/SentinelCore.exe'


def desktop_bundle_hash(root):
    """Hash the complete current build directory, not merely the apphost."""
    root = Path(root).resolve()
    directory = (root / DESKTOP_EXE).parent
    required = {'SentinelCore.exe', 'SentinelCore.dll', 'SentinelCore.deps.json',
                'SentinelCore.runtimeconfig.json', 'System.Management.dll'}
    if not directory.is_dir() or directory.resolve() != directory:
        return None
    if not all(safe_file(root, (directory / n).relative_to(root)) for n in required):
        return None
    # The retired PowerShell collector must not remain in the runtime bundle.
    if (directory / 'ReadStatus.ps1').exists():
        return None
    digest = hashlib.sha256()
    for p in sorted(directory.rglob('*')):
        if p.resolve() != p or p.is_symlink():
            return None
        if p.is_file():
            value = hashlib.sha256(p.read_bytes()).hexdigest()
            digest.update((p.relative_to(directory).as_posix() + '\0' + value + '\n').encode('utf-8'))
        elif not p.is_dir():
            return None
    return digest.hexdigest()


SERVICE_PROJECT = 'desktop/SentinelCore.ServiceLab/SentinelCore.ServiceLab.csproj'
SERVICE_OUTPUT = 'desktop/SentinelCore.ServiceLab/bin/Release/net10.0-windows/win-x64'
SERVICE_TEST_OUTPUT = 'desktop/SentinelCore.ReadTests/bin/Release/net10.0-windows/win-x64/ServiceLab'
SERVICE_REQUIRED = frozenset({'SentinelCore.ServiceLab.exe', 'SentinelCore.ServiceLab.dll',
                              'SentinelCore.ServiceLab.deps.json', 'SentinelCore.ServiceLab.runtimeconfig.json',
                              'SentinelCore.Core.dll', 'System.Management.dll'})


def service_bundle_hash(root, copied=False):
    """Fingerprint the complete lab bundle, including nested dependencies and names."""
    root = Path(root).resolve()
    directory = root / (SERVICE_TEST_OUTPUT if copied else SERVICE_OUTPUT)
    try:
        if directory.resolve() != directory or not directory.is_dir():
            return None
        if not all(safe_file(root, (directory / name).relative_to(root)) for name in SERVICE_REQUIRED):
            return None
        digest = hashlib.sha256()
        for current, dirs, files in os.walk(directory, followlinks=False):
            here = Path(current)
            for name in dirs + files:
                item = here / name
                if item.is_symlink() or item.resolve() != item:
                    return None
            for name in files:
                if not (here / name).is_file():
                    return None
        for item in sorted(directory.rglob('*'), key=lambda p: PureWindowsPath(p.relative_to(directory).as_posix())):
            if item.is_file():
                value = hashlib.sha256(item.read_bytes()).hexdigest()
                digest.update((item.relative_to(directory).as_posix() + '\0' + value + '\n').encode('utf-8'))
        return digest.hexdigest()
    except (OSError, RuntimeError):
        return None
