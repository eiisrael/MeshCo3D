<p align="center">
  <img src="src/web/assets/icon.svg" alt="Logo MeshCo3D" width="180">
</p>

# MeshCo3D

MeshCo3D is a Windows desktop browser for exploring web pages, identifying 3D resources, previewing models and using local capture/export workflows.

> **Project status:** experimental. The application builds and starts in the configured Windows environment, but the complete set of capture, conversion and rigging workflows has not yet received full regression testing.

## Features

- Tabbed desktop browser powered by Microsoft Edge WebView2.
- Capture panel for resources detected on supported web pages.
- Built-in 3D viewer and local model inspection.
- Model processing and export workflows for supported 3D formats.
- Local settings, rig data and download storage.
- SHA-256 manifest generated for the packaged distribution.

Supported resources and operations depend on the source website and the structure of the model data. Not every site or file is guaranteed to work.

## Technology

- C# / Windows Forms
- .NET Framework 4.8
- x86 (32-bit) Windows executable
- Microsoft Edge WebView2 Runtime
- Microsoft.Web.WebView2 1.0.2210.55
- Roslyn compiler 5.12.0

## Run the packaged application

1. Use a supported Windows environment.
2. Install the Microsoft Edge WebView2 Runtime: https://developer.microsoft.com/microsoft-edge/webview2/.
3. Keep the complete dist folder together; do not separate the executable from its DLLs, assets, native or web resources.
4. Start dist/MeshCo3D.exe.

The project targets .NET Framework 4.8. The corresponding Windows runtime and framework components must be available on the machine.

## Build from source

The repository includes the WebView2 dependencies and the build script. The build host also needs:

- .NET Framework 4.8 reference assemblies.
- Roslyn / Microsoft.Net.Compilers.Toolset 5.12.0, with csc.exe available at:

    %USERPROFILE%\Documents\REA-3DBrowser-analysis\tools\Roslyn\package\tasks\net472\csc.exe

From the repository root, run:

    powershell -ExecutionPolicy Bypass -File .\tools\build.ps1

To build into a separate staging directory:

    powershell -ExecutionPolicy Bypass -File .\tools\build.ps1 -OutputDirectory .\build-output

The build script validates the x86 PE architecture, copies the required runtime files and creates manifest-sha256.csv. It does not launch the application automatically.

## Repository layout

| Path | Purpose |
|---|---|
| src/desktop/ | C# desktop application |
| src/web/ | Home page, capture panel, viewer and web assets |
| dependencies/ | WebView2 managed and native dependencies |
| tools/ | Build tooling |
| docs/ | Public build, architecture, provenance and security notes |
| dist/ | Packaged application and SHA-256 manifest |
| models/ | Local model/download output; user files are not included |

## Data storage and privacy

MeshCo3D stores application data locally under:

    %LOCALAPPDATA%\MeshCo3D\

This location can contain application settings, saved rig data, logs and the WebView2 browser profile. The browser profile may contain cookies, history, cached site content, local storage and other website data.

The application is a browser: when a user visits a website, that website receives the normal network requests and information associated with the visit. MeshCo3D does not make third-party websites' own data practices disappear.

Logs are designed to redact common credential patterns and sanitize URL query strings, but no automatic redaction can guarantee that every sensitive value is removed. Review logs before sharing them.

Do not publish or commit browser profiles, cookies, settings, logs, downloaded models, captures, screenshots, local build outputs or credentials. The repository .gitignore excludes common local-data and temporary-file locations.

See SECURITY.md, COPYRIGHT.md and docs/PROVENANCE.md.

## Copyright and licensing

Copyright © 2026 eiisrael. All rights reserved in original MeshCo3D contributions.

Public visibility of this repository does not by itself grant permission to copy, modify, redistribute or sublicense its contents. No open-source license is granted by this repository unless a LICENSE file is added. Third-party libraries, brands and materials remain subject to their respective rights and licenses.

The codebase contains reconstructed and adapted material from an earlier 3D browser distribution. See docs/PROVENANCE.md; this copyright notice does not claim ownership of third-party or upstream material.

## Language

Português (Brasil): README.pt-BR.md