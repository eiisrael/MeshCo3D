# Build and validation

## Build environment

- Windows
- .NET Framework 4.8 reference assemblies
- Microsoft Edge WebView2 Runtime for execution
- Roslyn / Microsoft.Net.Compilers.Toolset 5.12.0
- WebView2 dependencies in dependencies/

The build script expects the Roslyn compiler at:

    %USERPROFILE%\Documents\REA-3DBrowser-analysis\tools\Roslyn\package\tasks\net472\csc.exe

## Build

    powershell -ExecutionPolicy Bypass -File .\tools\build.ps1

Optional staging output:

    powershell -ExecutionPolicy Bypass -File .\tools\build.ps1 -OutputDirectory .\build-output

The script compiles the 33 C# source files as a Windows Forms x86 executable, verifies PE architecture, copies runtime assets and writes a SHA-256 manifest. It does not start the app.

## Validation status

The packaged build was compiled successfully in its configured Windows environment and the distribution manifest was checked. Full functional regression remains necessary for website capture, model downloads, conversion/export, rigging and long-running browser sessions.

A successful build or first launch is not a substitute for those feature-level tests.