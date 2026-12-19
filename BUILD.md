# Build on Windows

Install Visual Studio 2022 with the C++ desktop workload, x86 and x64 build tools, a Windows SDK, the .NET 8 SDK and .NET Framework 4.8 targeting pack. Install SimHub separately. Set SimHubDir to the folder containing SimHub.Plugins.dll and GameReaderCommon.dll if the default location is unsuitable. NuGet restore may need network access.

Run BUILD_WINDOWS.cmd from the source root. Inspect Rebuilt-x86 and the verification output. Deploy only the matched ShiftLab.dll, ShiftLabNative.dll and the AB9Visibility helpers. Keep test executables out of the installation. The release uses ABI 148. The Windows MSVC build path needs independent Windows verification. The packaged native binary was built with MinGW-w64 and retained from 0.48.

The managed checks use dotnet run --project Tests -c Release. The startup harness uses dotnet run --project Verification/Startup -c Release. Compile Native/Test.cpp and Native/DriverTest.cpp separately with C++17 and assertions enabled for geometry and simulated driver checks. None of these runs needs an attached base.
