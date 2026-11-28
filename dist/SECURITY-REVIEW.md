# Security review and hardening — 2026-11-28

## Result and scope

No malware was identified in the reviewed source or signature scan. This is not a guarantee of malware absence or a complete memory-safety audit. Reviewed the launcher, startup/shutdown, input hooks, file/log output, command parsing, executable patching and representative gameplay code; searched the complete source tree for network, credential, persistence, shell/process and registry behavior. Optional research probes write local diagnostic logs and an executable image dump; they are disabled in the shipped build. No exfiltration, credential collection, downloader or persistence mechanism was identified.

Upstream is `jb1384/Pegasus-Client-MCBE` at `6a1780e1d28f5ade8f31dd7ea03d204897e39359`. A fresh `git ls-remote` check found the same main revision. Upstream prebuilt EXE/DLL files remain excluded from the working distribution; their history is retained in Git. All shipped executable code was rebuilt from source.

## Changes in this review

1. **Reduce DLL substitution during loading.** Previously the SHA-256 verification handle closed before injection. The launcher now retains a FileShare.Read handle through the loading attempt, denying concurrent writes/deletion of that file. Hash failure closes the handle. Tests cover rejection of changed bytes, concurrent write exclusion, read compatibility and cleanup. This does not defend against an attacker who already controls the launcher or the surrounding directory tree; it is not a system-wide trust boundary.
2. **Reject a second Ghostor DLL from another directory.** Duplicate detection now recognizes the GhostorClient.dll module basename, case-insensitively, as well as upstream names and the requested full path. This prevents accidental installation of duplicate hooks through the launcher. Other injectors are outside that control.
3. **Check compatibility inside the DLL.** Before initializing the framework, the DLL validates the host name and bounded PE metadata, including x64 architecture, optional header format, timestamp and image size. It stays inert in unsupported hosts, even if another injector bypasses the EXE's checks. The disposable self-test host therefore tests loading only, not game hooks. PE metadata is a compatibility check, not proof of file authenticity.
4. **Remove permanent writable/executable trampoline allocations.** Five allocations in the splash, AntiKnockback, Reach and gameplay ejection hooks now start read/write and become read/execute before publication. Protection failures abort installation and free unpublished buffers. Brief writable code-page windows are still necessary while the existing hooks patch game instructions; this change does not remove those windows or certify hook concurrency safety.

## Expected sensitive behavior

The launcher intentionally uses OpenProcess, VirtualAllocEx, WriteProcessMemory and CreateRemoteThread/LoadLibraryW for the selected Minecraft process. It grants packaged applications read/execute access to the bundled DLL. These functions can trigger antivirus heuristics, but are consistent with the requested client. The only subprocess path found in the launcher is its explicit disposable self-test mode.

The DLL intentionally patches game memory and uses a low-level keyboard hook for local controls. No keyboard-data transmission or keystroke file logging was identified. Logs use `%LOCALAPPDATA%/GhostorClient/framework.log`. The game code still contains native pointers, experimental modules and hook lifecycle complexity that can cause crashes independently of malware. No in-game dynamic security analysis was available.

The rebuilt DLL imports KERNEL32.dll, USER32.dll, GDI32.dll and dwmapi.dll. It statically links the release C++ runtime. The EXE pins the matching DLL hash; SHA256SUMS.txt accompanies the package. Hashes identify these outputs; they do not establish trust by themselves.

## Malware scan

ClamAV 1.5.4 with signatures downloaded on the review date: daily 28195, main 63, bytecode 339; 3,628,222 known signatures. The follow-up scan covered 99 files (source plus rebuilt EXE/DLL) and reported **0 infected files**. See `validation/security-clamav.txt`. Signature scans cannot rule out unknown malware.

## Latest-version investigation

The source remains tied to Minecraft 1.26.4501.0, PE timestamp 0x6A8378BA and image size 0x12888000. Upstream has no newer revision. Mojang's [release index](https://feedback.minecraft.net/hc/en-us/sections/360001186971-Release-Changelogs) documents newer Windows releases; its [issue tracker](https://bugs.mojang.com/browse/MCPE-244583) also identifies a Windows 1.26.6501.0 executable. These sources do not supply replacement native layouts.

No current Minecraft.Windows.exe was found in the project workspaces or Wine installation. A reliable port needs analysis of the intended Windows executable and validation of the native signatures, object layouts and inventory behavior. No guessed offsets or blanket version bypass was introduced. **Latest-version compatibility is not implemented. AutoTotem's native game adapter also remains unavailable.**

## Validation of this rebuild

All 17 Windows C++ tests passed under isolated Wine with assertions enabled in Release. The C# security regression tests passed. The rebuilt launcher self-test verified its DLL hash and loaded it into a disposable x64 process; no Minecraft process was touched. The game-host guard correctly rejected the test executable in its dedicated regression test. The module-specific hook installation paths still require a matching game process for end-to-end validation. Logs are in `validation/security-windows-tests.txt`, `validation/injector-security-tests.txt` and `validation/security-launcher-self-test.txt`.

## Installer and launcher follow-up

Added an unsigned NSIS per-user installer: fixed LocalAppData Programs destination, current-user Start menu shortcut, Windows Apps uninstall registration, bundled-file hash verification, x64/.NET 4.8 prerequisites, and busy-file checks. Uninstall deletes named application files only, not arbitrary user files or log directories. This intentionally adds uninstall registry entries; it does not add persistence via startup tasks or services.

Launcher fixes: skip sessions that exit or become inaccessible during Refresh; compare process start time to reject reused PIDs; prevent a user close while a load is pending and avoid accessing disposed UI controls after asynchronous completion; give a useful missing-DLL error; and grant packaged Minecraft read/execute on the application directory as well as the DLL. DLL resolution continues to use the executable's directory, never the working directory. Added `--verify-files` for installer validation without loading Minecraft.

The launcher security regression tests passed again, including process-identity checks. Isolated Wine tests passed prerequisite rejection, fresh install, byte-for-byte payload verification, Start menu shortcut creation, DLL verification from a different working directory, reinstall, uninstall registration/removal, and preservation of user-added files. Wine Mono was used with an explicit simulated .NET registry prerequisite; this is not a native Windows/.NET 4.8 or AppContainer permissions test. No native DLL code changed in this follow-up, and the previously reported 17 native test results apply to that unchanged DLL. Latest-game and AutoTotem support are still incomplete.
