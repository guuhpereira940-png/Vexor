# VEXOR — Universal Runtime Manager

[Português (Brasil)](README.pt-BR.md) | English

VEXOR is an independent, customizable Windows game launcher and runtime manager. Its purpose is to organize locally available games and tools, provide hardware-aware informational recommendations, and make launching and monitoring easier. It is not a game port, emulator, game distributor or compatibility-layer development project.

## Features
- Monochrome Crystal interface; local game launching with or without the existing optional runtime adapter.
- Hardware overview and local performance history (when supported telemetry exists).
- Community recommendations from the public [PortWatch VI](https://github.com/4lwayz/portwatch-vi) tracker and Lab. Data is refreshed when the Runtimes page is opened and every five minutes while it is visible; upstream publication times vary.
- Heuristic ordering uses community Lab scores, GPU vendor reports, sample count, reported success share and observed RAM/VRAM pressure. These are not measurements for your exact CPU/GPU, minimum system requirements, security audits or guarantees of playability.
- Known removed, flagged, archived and takedown entries are filtered; candidate GitHub repository availability is checked. During GitHub rate limits, community statistics remain visible but unverified repository links are disabled. Repository availability alone does not establish lawful distribution or trustworthy executables.
- English and Brazilian Portuguese navigation, main screens and catalog; some legacy diagnostic/error text is still being translated.
- Local storage under %LOCALAPPDATA%\Vexor. No hardware or session telemetry is uploaded by VEXOR. Public GitHub requests expose ordinary network metadata to the service.

## Build and install
Requirements: Windows 10/11, .NET 10 SDK for building and .NET 10 Desktop Runtime for running framework-dependent builds.

From the project directory:

    dotnet build Vexor.csproj -c Release
    dotnet run --project Tests/Tests.csproj
    powershell -NoProfile -File .\Install-Vexor.ps1

The install script publishes VEXOR into the current user's Programs directory and creates a Start menu shortcut. No administrator privileges are requested. Windows controls pinning; open Start, find VEXOR, and choose Pin to Start if desired. To change language, use Preferences and reopen the app.

On first launch, open Library and use the + icon to select one or more authorized, installed game executables. Select a game and press Play (or double-click). The library persists locally; removing an entry never deletes the game. No game download or runtime is required. Existing optional runtime configurations appear as separate entries. Configure them in Preferences only if needed. Use --clean-preview to inspect an isolated empty first-run profile. The legacy managed adapter remains optional; catalog entries are informational and do not automatically download, install or execute third-party binaries. Other adapters are not implemented yet.

## Responsible use / anti-piracy policy

**VEXOR does not support, endorse, facilitate or promote piracy.** We do not develop, contribute to, or distribute any game port. We do not provide game files, leaked builds, cracks, keys, DRM bypass mechanisms, or links to unauthorized copies. Users must obtain software legally and follow applicable licenses, terms of service and copyright law. VEXOR does not claim affiliation with any game publisher, platform, runtime project or PortWatch. Third-party software and trademarks belong to their respective owners. The public community data is used only as informational metadata; a project being listed is not an endorsement.

Do not submit copyrighted game content, keys, unauthorized downloads or requests to bypass protections in issues or pull requests. Report security concerns privately where possible.

## Development status

Version 0.5.0 is a development preview. Source publication is not a signed installer release. Runtime installation and rollback must be tested on isolated systems. Additional adapters, complete localization, separate storage volumes, signed releases and broader hardware matching remain work in progress. No license grant is implied by public visibility; a distribution license has not yet been selected.
