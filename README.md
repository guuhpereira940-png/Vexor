# VEXOR — Game Launcher

[Português (Brasil)](README.pt-BR.md) · [Download latest release](https://github.com/guuhpereira940-png/Vexor/releases/latest)

VEXOR is an independent Windows launcher for games and applications already installed on your computer. It offers a persistent local library, per-game launch profiles, hardware information and optional runtime management. It is not a game store, port, emulator or distributor.

## Download

Open [Releases](https://github.com/guuhpereira940-png/Vexor/releases/latest) and expand **Assets**.

| File | Purpose |
| --- | --- |
| Vexor-Setup-win-x64.exe | Recommended: install for your user and create a Start menu shortcut. |
| Vexor-Portable-win-x64.zip | Extract and open Vexor.exe without installation. |
| SHA256SUMS.txt | Verify download integrity. |

Windows 10/11 x64. The bundle contains .NET Desktop Runtime; no separate SDK or .NET installation is required. The preview is **not Authenticode-signed**. Windows may warn you. Verify the origin and checksum before deciding whether to run it; do not disable security protections.

## Quick start

1. Run the setup and confirm installation. Open VEXOR from Start. Right-click its Start entry to pin it if desired.
2. In **Library**, use **Add game (+)** or the magnifier to discover local Steam/Epic installations. Other stores can be added manually.
3. Select the actual executable of a legally installed game. Steam discovery identifies folders; Epic may suggest the executable recorded in its manifest. Confirm the selection yourself.
4. Review the proposed name and working directory. Keep arguments empty unless the game officially supports the arguments you need. Native Windows launch is the default; no extra runtime is necessary.
5. Choose **Add**, select the game, and press the play icon or double-click the row. The gear edits its profile, history shows completed processes and exit codes, and the trash icon removes only the library entry.
6. Change the language in Preferences and reopen VEXOR. The Library help icon opens this guide.

## Troubleshooting

- Game does not open: check the executable and working directory, clear custom arguments, and try the official store's launch procedure. VEXOR cannot bypass authentication, licensing or DRM. A process may hand off to a different process; exit code zero does not prove gameplay worked.
- Game not discovered: add it manually using +. Discovery reads installed Steam/Epic manifests and never downloads games.
- Optional runtime: only use lawful, compatible software from official sources. The existing optional adapter is separate from native profiles; it does not work for every game. The community catalog is informational.
- Performance: Lab displays supported runtime telemetry; native session history records process duration and exit code, not FPS.
- Updates: use Updates or the Releases page. Unsigned previews require manual download. Automatic installation remains limited to a configured signed MSI with verified digest and publisher certificate.
- Data: library, settings and history remain in %LOCALAPPDATA%\Vexor, including in portable mode. Updates preserve these files.
- Verify SHA-256: use PowerShell Get-FileHash -Algorithm SHA256 on the downloaded file and compare with SHA256SUMS.txt. A checksum is not a publisher signature.

## Optional runtime catalog and privacy

Public [PortWatch VI](https://github.com/4lwayz/portwatch-vi) metadata is displayed in Runtimes with hardware-aware heuristics. It is not a guarantee of compatibility, legality or performance. GitHub rate limits disable unverified repository links. No third-party binary is automatically downloaded or executed by the catalog. VEXOR does not upload hardware or session logs; normal public network requests expose connection metadata.

## Responsible use

**VEXOR does not support, endorse, facilitate or promote piracy.** It does not develop, contribute to, or distribute game ports, game files, leaked builds, cracks, keys or DRM bypasses. Use software you are legally authorized to use and respect licenses, platform terms and copyright law. VEXOR is not affiliated with publishers, storefronts, runtime projects or PortWatch. Do not post unauthorized content or links in issues.

## Development

Build on Windows with .NET 10 SDK:

    dotnet build Vexor.csproj -c Release
    dotnet run --project Tests/Tests.csproj
    dotnet publish Vexor.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true

Use --clean-preview for an isolated empty profile. Install-Vexor.ps1 is for developers. Microsoft runtime notices are in Licenses and embedded in the installer. This is a development preview: signed production releases, complete localization, broader discovery and multiple independent runtime profiles remain pending. No separate source redistribution license has been selected.
