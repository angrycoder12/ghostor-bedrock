#pragma once
#include <Windows.h>
#include <cstddef>
#include <cstdint>
#include <cwchar>

namespace utility::integration {
inline bool supported_host_headers(const IMAGE_DOS_HEADER& dos, const IMAGE_NT_HEADERS64& nt) noexcept {
    return dos.e_magic == IMAGE_DOS_SIGNATURE && dos.e_lfanew >= static_cast<LONG>(sizeof(IMAGE_DOS_HEADER)) &&
        dos.e_lfanew <= 0x100000 && nt.Signature == IMAGE_NT_SIGNATURE &&
        nt.FileHeader.Machine == IMAGE_FILE_MACHINE_AMD64 &&
        nt.FileHeader.SizeOfOptionalHeader == sizeof(IMAGE_OPTIONAL_HEADER64) &&
        nt.OptionalHeader.Magic == IMAGE_NT_OPTIONAL_HDR64_MAGIC &&
        nt.FileHeader.TimeDateStamp == 0x6A8378BA && nt.OptionalHeader.SizeOfImage == 0x12888000 &&
        nt.OptionalHeader.SizeOfHeaders >= static_cast<std::size_t>(dos.e_lfanew) + sizeof(nt) &&
        nt.OptionalHeader.SizeOfHeaders <= nt.OptionalHeader.SizeOfImage;
}
// This gate also applies when a third-party injector bypasses Ghostor.exe.
// Unsupported hosts load the DLL inertly: no game hooks or keyboard hook.
inline bool supported_current_host() noexcept {
    wchar_t path[32768]{};
    const DWORD length=GetModuleFileNameW(nullptr,path,32768);
    if(!length || length>=32768) return false;
    const auto* slash=std::wcsrchr(path,L'\\');
    if(_wcsicmp(slash ? slash+1 : path,L"Minecraft.Windows.exe")!=0) return false;
    const auto base=reinterpret_cast<std::uintptr_t>(GetModuleHandleW(nullptr));
    if(!base) return false;
    IMAGE_DOS_HEADER dos{}; SIZE_T copied{};
    if(!ReadProcessMemory(GetCurrentProcess(),reinterpret_cast<void*>(base),&dos,sizeof(dos),&copied) || copied!=sizeof(dos) ||
       dos.e_magic!=IMAGE_DOS_SIGNATURE || dos.e_lfanew<static_cast<LONG>(sizeof(dos)) || dos.e_lfanew>0x100000) return false;
    IMAGE_NT_HEADERS64 nt{};
    if(!ReadProcessMemory(GetCurrentProcess(),reinterpret_cast<void*>(base+dos.e_lfanew),&nt,sizeof(nt),&copied) || copied!=sizeof(nt)) return false;
    return supported_host_headers(dos,nt);
}
}
