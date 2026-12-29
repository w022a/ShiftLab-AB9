# Build on Windows

Install Visual Studio 2022 with the C++ desktop workload, x86 and x64 build tools, a Windows SDK, the .NET 8 SDK and .NET Framework 4.8 targeting pack. Install SimHub separately. Set SimHubDir to the folder containing SimHub.Plugins.dll and GameReaderCommon.dll if the default location is unsuitable. NuGet restore may need network access.

## Build 1.33

Run `BUILD_WINDOWS.cmd` from the extracted root. It uses the x64 and x86 Visual Studio toolchains to build the visibility tools, compiles the native checks and driver, runs the managed suite and builds the WPF plugin. The supplied DashTemplates folder is copied into the build. The output goes to `Rebuilt-x86`. The script checks the assembly version and native ABI with 32-bit Windows PowerShell. It does not install the plugin.

Expect managed version **1.33.0.0** and native **ABI 201**. Install the plugin pair, AB9Visibility and DashTemplates together. Keep the Notices folder with the distribution ZIP. Never install the test executables. The packaged native DLL was cross-compiled using MinGW-w64. See [source and verification notes](PORT.md) for the managed assembly changes. A local rebuild can differ in bytes from the release. The local MSVC build and SimHub rendering still require Windows verification.

## Offline verification

- Run `dotnet run --project Tests -c Release` for the managed checks.
- Run `dotnet run --project Verification/Startup -c Release` for the simulated startup and overlay checks.
- Build `Native/Test.cpp` and `Native/DriverTest.cpp` separately as C++17 executables with assertions enabled. These use simulated input and driver calls.
- Compile `Verification/Diagonal.cpp` and `Verification/OuterRail.cpp` separately as C++17 executables with assertions enabled to replay the outer-rail tests.
- The Windows download includes the installation files and manifest. The source-only archive omits them. For a rebuild, use the verification step in `BUILD_WINDOWS.cmd`.
- For the packaged files, `CHECK_WINDOWS.cmd` checks the SHA-256 manifest and matched versions without opening the device. It does not authenticate the publisher.
