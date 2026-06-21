// RisottoDesktop Launcher
// Native C++ bootstrapper that:
// 1. Checks for .NET 10 runtime and installs if missing
// 2. Checks for application updates
// 3. Loads the main application DLL

#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <shlwapi.h>
#include <string>
#include "dotnet_runtime.h"
#include "updater.h"

#pragma comment(lib, "shlwapi.lib")

constexpr auto APP_NAME = L"RisottoDesktop";
constexpr auto MAIN_EXE = L"RisottoDesktop.exe";

// Get the directory where the launcher executable is located
std::wstring GetLauncherDirectory()
{
    wchar_t path[MAX_PATH];
    GetModuleFileNameW(nullptr, path, MAX_PATH);
    PathRemoveFileSpecW(path);
    return std::wstring(path);
}

// Entry point
int WINAPI wWinMain(
    _In_ HINSTANCE hInstance,
    _In_opt_ HINSTANCE hPrevInstance,
    _In_ LPWSTR lpCmdLine,
    _In_ int nShowCmd)
{
    UNREFERENCED_PARAMETER(hPrevInstance);
    UNREFERENCED_PARAMETER(lpCmdLine);
    UNREFERENCED_PARAMETER(nShowCmd);

    // Get launcher directory
    std::wstring launcherDir = GetLauncherDirectory();
    std::wstring mainExePath = launcherDir + L"\\" + MAIN_EXE;

    // Step 1: Apply any staged update BEFORE loading the main app. The app stages + verifies an
    // update into {install}\.update\staged and writes ready.json; we (the launcher) apply it now,
    // since the app can't replace its own running files. Fail-safe: errors still launch the current
    // version.
    ApplyStagedUpdateIfPresent(launcherDir);

    // Step 2: Verify .NET 10 runtime is installed
    if (!IsDotNetRuntimeInstalled())
    {
        int result = MessageBoxW(
            nullptr,
            L"RisottoDesktop requires .NET 10 Desktop Runtime to run.\n\n"
            L"Would you like to download and install it now?\n\n"
            L"This will download approximately 50MB and may take a few minutes.",
            L"RisottoDesktop - Runtime Required",
            MB_YESNO | MB_ICONINFORMATION
        );

        if (result != IDYES)
        {
            MessageBoxW(
                nullptr,
                L"Application cannot start without .NET 10 Runtime.\n\n"
                L"You can download it manually from:\n"
                L"https://dotnet.microsoft.com/download/dotnet/10.0",
                L"RisottoDesktop - Installation Cancelled",
                MB_OK | MB_ICONWARNING
            );
            return 1;
        }

        // Install the runtime
        if (!InstallDotNetRuntime())
        {
            MessageBoxW(
                nullptr,
                L"Failed to install .NET 10 Runtime.\n\n"
                L"Please download and install it manually from:\n"
                L"https://dotnet.microsoft.com/download/dotnet/10.0",
                L"RisottoDesktop - Installation Failed",
                MB_OK | MB_ICONERROR
            );
            return 1;
        }

        // Verify installation
        if (!IsDotNetRuntimeInstalled())
        {
            MessageBoxW(
                nullptr,
                L"Runtime installation completed but verification failed.\n\n"
                L"Please restart your computer and try again.",
                L"RisottoDesktop - Verification Failed",
                MB_OK | MB_ICONWARNING
            );
            return 1;
        }

        MessageBoxW(
            nullptr,
            L".NET 10 Runtime installed successfully!\n\n"
            L"RisottoDesktop will now start.",
            L"RisottoDesktop - Installation Complete",
            MB_OK | MB_ICONINFORMATION
        );
    }

    // Step 3: Load and run the main application
    if (!PathFileExistsW(mainExePath.c_str()))
    {
        std::wstring errorMsg = L"Main application not found:\n" + mainExePath + L"\n\n"
            L"Please reinstall the application.";
        MessageBoxW(
            nullptr,
            errorMsg.c_str(),
            L"RisottoDesktop - Error",
            MB_OK | MB_ICONERROR
        );
        return 1;
    }

    // Load the .NET runtime and execute the main application
    int exitCode = LoadAndRunDotNetApp(mainExePath.c_str(), launcherDir.c_str());

    return exitCode;
}
