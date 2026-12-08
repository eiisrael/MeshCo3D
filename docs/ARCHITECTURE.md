# Architecture overview

## Desktop host

src/desktop/ contains the C# Windows Forms host, tab/navigation lifecycle, WebView2 initialization, application settings, logging, model processing and export code.

## Web interface

src/web/ contains the home page, capture panel, 3D viewer, browser injection scripts, styles and static assets loaded by WebView2.

## Dependencies and distribution

- dependencies/ contains the WebView2 managed assemblies and architecture-specific native loader.
- tools/build.ps1 compiles the desktop sources, stages web resources and dependencies, then writes a SHA-256 manifest.
- dist/ contains the packaged executable, required runtime files, web resources and manifest.

## Local user data

Runtime data is stored outside the source tree in %LOCALAPPDATA%\MeshCo3D\. This separates the browser profile and user settings from the public source repository.