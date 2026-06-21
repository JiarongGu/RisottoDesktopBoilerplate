// Two-phase staged-update apply (launcher side).
//
// The running app stages a verified update under {install}\.update\staged and writes
// {install}\.update\ready.json (see RisottoDesktop.Modules.Update.UpdateService). On the next launch
// THIS launcher applies it — the app can't replace its own files, but the launcher (which exits
// before the app runs) can. Fail-safe: any error leaves the current install intact and still launches.
#pragma once

#include <windows.h>
#include <string>

// If a verified staged update is present (ready.json exists), apply it: overlay staged files onto the
// install dir (EXCLUDING this launcher exe), then clear staging. Returns true if an update was applied.
// Never throws; on any failure it logs (debug) and returns false so the current version still launches.
bool ApplyStagedUpdateIfPresent(const std::wstring& installDir);
