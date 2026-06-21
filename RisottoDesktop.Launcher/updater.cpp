// Two-phase staged-update apply (launcher side). See updater.h.
#include "updater.h"
#include <windows.h>
#include <shlwapi.h>
#include <shellapi.h>
#include <string>

#pragma comment(lib, "shlwapi.lib")
#pragma comment(lib, "shell32.lib")

// The launcher's own file name — never overwrite it from staged content (it's running / locked, and
// the staged manifest excludes it by construction).
static const wchar_t* LAUNCHER_EXE_NAME = L"RisottoDesktop.Launcher.exe";

static std::wstring JoinPath(const std::wstring& a, const std::wstring& b)
{
    if (a.empty()) return b;
    if (a.back() == L'\\' || a.back() == L'/') return a + b;
    return a + L"\\" + b;
}

// Recursively copy the contents of srcDir over dstDir, skipping a file named skipName at the top level.
static bool CopyTreeOverlay(const std::wstring& srcDir, const std::wstring& dstDir,
                            const std::wstring& skipName)
{
    std::wstring pattern = JoinPath(srcDir, L"*");
    WIN32_FIND_DATAW fd{};
    HANDLE h = FindFirstFileW(pattern.c_str(), &fd);
    if (h == INVALID_HANDLE_VALUE) return true; // empty / nothing to copy

    bool ok = true;
    do
    {
        const std::wstring name = fd.cFileName;
        if (name == L"." || name == L"..") continue;

        const std::wstring src = JoinPath(srcDir, name);
        const std::wstring dst = JoinPath(dstDir, name);

        if (fd.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY)
        {
            CreateDirectoryW(dst.c_str(), nullptr);
            if (!CopyTreeOverlay(src, dst, L"")) ok = false; // skipName only applies at top level
        }
        else
        {
            // Never overwrite the running launcher.
            if (!skipName.empty() && _wcsicmp(name.c_str(), skipName.c_str()) == 0) continue;
            if (!CopyFileW(src.c_str(), dst.c_str(), FALSE))
            {
                OutputDebugStringW((L"[Launcher] Failed to copy: " + dst + L"\n").c_str());
                ok = false;
            }
        }
    } while (FindNextFileW(h, &fd));

    FindClose(h);
    return ok;
}

// Best-effort recursive delete of a directory (used to clear the .update folder after applying).
static void RemoveDirRecursive(const std::wstring& dir)
{
    // SHFileOperation needs a double-null-terminated path.
    std::wstring from = dir;
    from.push_back(L'\0');
    from.push_back(L'\0');

    SHFILEOPSTRUCTW op{};
    op.wFunc = FO_DELETE;
    op.pFrom = from.c_str();
    op.fFlags = FOF_NO_UI | FOF_NOCONFIRMATION | FOF_SILENT;
    SHFileOperationW(&op);
}

bool ApplyStagedUpdateIfPresent(const std::wstring& installDir)
{
    const std::wstring updateDir = JoinPath(installDir, L".update");
    const std::wstring stagedDir = JoinPath(updateDir, L"staged");
    const std::wstring readyFile = JoinPath(updateDir, L"ready.json");

    // The signal to apply is ready.json (written LAST by the app, after SHA-256 verification).
    if (!PathFileExistsW(readyFile.c_str())) return false;
    if (!PathFileExistsW(stagedDir.c_str()))
    {
        // ready.json without staged content — inconsistent; clear and skip.
        RemoveDirRecursive(updateDir);
        return false;
    }

    OutputDebugStringW(L"[Launcher] Applying staged update...\n");

    // Overlay staged files onto the install dir, never touching the launcher itself.
    bool ok = CopyTreeOverlay(stagedDir, installDir, LAUNCHER_EXE_NAME);

    // Clear staging regardless: a partial apply that re-runs every launch is worse than one attempt.
    // (A failed copy still leaves the previous, working files in place for the unchanged ones.)
    RemoveDirRecursive(updateDir);

    OutputDebugStringW(ok ? L"[Launcher] Update applied.\n" : L"[Launcher] Update applied with errors.\n");
    return ok;
}
