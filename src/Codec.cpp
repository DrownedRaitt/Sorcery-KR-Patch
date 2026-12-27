
// sorcery-codec.dll, x64. Only the installer supplies data streams.
// Crunch Library Copyright (c) 2010-2016 Richard Geldreich, Jr.
// See ThirdParty.txt for the notices for Crunch, texture2ddecoder and zlib.
#define NOMINMAX
#define WIN32_LEAN_AND_MEAN
#include <stdint.h>
#include <string.h>
#include <new>
#include "crn_decomp.h"
#include "zlib.h"
#define API extern "C" __declspec(dllexport) int __cdecl

// KTX 1 integers are little endian in the supported Windows builds.
API ExpandAtlas(const unsigned char* input, int size, unsigned char* out, int cap) {
    if (!input || !out || size < 64 || cap < 68 || cap > 32*1024*1024) return 0;
    crnd::crn_texture_info info;
    if (!crnd::crnd_get_texture_info(input, size, &info) ||
        info.m_faces != 1 || info.m_format != cCRNFmtDXT5 ||
        info.m_width > 4096 || info.m_height > 4096 ||
        info.m_levels == 0 || info.m_levels > 13) return 0;
    const uint32_t header[] = {0x04030201,0,1,0,0x83f3,0x1908,
        info.m_width,info.m_height,0,0,1,info.m_levels,0};
    memcpy(out,"\xabKTX 11\xbb\r\n\x1a\n",12);
    memcpy(out+12,header,sizeof(header));
    int pos=64;
    auto state = crnd::crnd_unpack_begin(input,size);
    if (!state) return 0;
    for (uint32_t i=0;i<info.m_levels;++i) {
        uint32_t x=(info.m_width>>i), y=(info.m_height>>i);
        uint32_t stride=16*((x?x+3:4)/4), bytes=stride*((y?y+3:4)/4);
        if (cap-pos < 4 || bytes>uint32_t(cap-pos-4)){pos=0;break;}
        memcpy(out+pos,&bytes,4);pos+=4;
        void* face=out+pos;
        if (!crnd::crnd_unpack_level(state,&face,bytes,stride,i)){pos=0;break;}
        pos+=bytes;
    }
    crnd::crnd_unpack_end(state);
    return pos;
}

API PackResource(const unsigned char* input, int size, unsigned char* out, int cap, int level) {
    if (!input || !out || size<1 || cap<1 || (level!=6 && level!=9)) return 0;
    uLongf length=static_cast<uLongf>(cap);
    return compress2(out, &length, input, static_cast<uLong>(size), level)==Z_OK ? int(length) : 0;
}
