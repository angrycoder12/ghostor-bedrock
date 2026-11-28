#include "../src/integration/HostCompatibility.hpp"
#include <cassert>
int main() {
    using namespace utility::integration;
    IMAGE_DOS_HEADER dos{}; dos.e_magic=IMAGE_DOS_SIGNATURE;dos.e_lfanew=0x80;
    IMAGE_NT_HEADERS64 nt{};nt.Signature=IMAGE_NT_SIGNATURE;
    nt.FileHeader.Machine=IMAGE_FILE_MACHINE_AMD64;
    nt.FileHeader.SizeOfOptionalHeader=sizeof(IMAGE_OPTIONAL_HEADER64);
    nt.FileHeader.TimeDateStamp=0x6A8378BA;
    nt.OptionalHeader.Magic=IMAGE_NT_OPTIONAL_HDR64_MAGIC;
    nt.OptionalHeader.SizeOfImage=0x12888000;nt.OptionalHeader.SizeOfHeaders=0x400;
    assert(supported_host_headers(dos,nt));
    for(int failure=0;failure<8;++failure) {
        auto d=dos;auto n=nt;
        switch(failure){case 0:d.e_lfanew=-1;break;case 1:d.e_lfanew=0x100001;break;
        case 2:n.Signature=0;break;case 3:n.FileHeader.Machine=IMAGE_FILE_MACHINE_I386;break;
        case 4:n.FileHeader.TimeDateStamp++;break;case 5:n.OptionalHeader.SizeOfImage++;break;
        case 6:n.OptionalHeader.SizeOfHeaders=32;break;case 7:n.OptionalHeader.Magic=IMAGE_NT_OPTIONAL_HDR32_MAGIC;break;}
        assert(!supported_host_headers(d,n));
    }
    assert(!supported_current_host()); // Test EXE must never activate game hooks.
}
