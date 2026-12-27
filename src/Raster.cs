// Rebuild an RGBA texture with its original stream layout. Pixel data comes
// from the local installation. The patch supplies changed bytes, row filter
// choices and compression decisions, including positions of LZ references.
using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace SorceryKR {
    internal static class Raster {
        static void Check(bool ok) {
            if (!ok) throw new InvalidDataException("이미지 조립 정보가 맞지 않습니다.");
        }
        internal static byte[] Read(Stream input,int count) {
            Check(count>=0 && count<=64*1024*1024);
            byte[] data=new byte[count];
            int pos=0;
            while(pos<count){
                int r=input.Read(data,pos,count-pos);
                if(r==0)throw new EndOfStreamException("패치의 일부가 누락되었습니다.");
                pos+=r;
            }
            return data;
        }
        internal static byte[] Inflate(byte[] data) {
            Check(data.Length>6 && (data[0]&15)==8);
            using (var source=new MemoryStream(data,2,data.Length-6,false))
            using (var z=new DeflateStream(source,CompressionMode.Decompress))
            using (var dst=new MemoryStream()) {
                var block=new byte[32768];int n;
                while((n=z.Read(block,0,block.Length))>0){
                    Check(dst.Length+n<32*1024*1024);
                    dst.Write(block,0,n);
                }
                return dst.ToArray();
            }
        }
        // Re-emit a zlib stream from its tree descriptions. No native encoder
        // or Windows imaging component is required for the PNG case.
        sealed class Writer {
            public readonly byte[] result;
            int offset=2,fill=0; uint buf=0;
            public Writer(int size){Check(size>=6&&size<24*1024*1024);result=new byte[size];}
            public void Put(int bits,int value) {
                buf|=((uint)value)<<fill;fill+=bits;
                while(fill>=8){
                    result[offset++]=(byte)buf;
                    fill-=8;buf>>=8;
                }
            }
            public void Segment(BinaryReader r) {
                int count=Int(r);Check(count>0&&count<=4096);
                while(count>=8){Put(8,r.ReadByte());count-=8;}
                if(count>0)Put(count,r.ReadByte()&((1<<count)-1));
            }
            public void Seal(){if(fill!=0)Put(8-fill,0);Check(offset==result.Length-4);}
        }
        static int Int(BinaryReader r) {
            int n=0;
            for(int shift=0;shift<28;shift+=7){
                int k=r.ReadByte();n|=(k&127)<<shift;
                if(k<128)return n;
            }
            throw new InvalidDataException("조립 정보의 길이가 잘못되었습니다.");
        }
        internal static byte[] Replay(byte[] raw,BinaryReader r) {
            int blocks=r.ReadInt32(),length=r.ReadInt32(),q=0;
            Check(blocks>0&&blocks<4096);
            var w=new Writer(length);
            w.result[0]=r.ReadByte();w.result[1]=r.ReadByte();
            for(int j=length-4;j<length;j++)w.result[j]=r.ReadByte();
            for(int block=0;block<blocks;block++){
                w.Segment(r);
                var lens=Read(r.BaseStream,288);
                var count=new int[16];var next=new int[16];var codes=new int[256];
                foreach(byte n in lens){Check(n<=15);if(n!=0)count[n]++;}
                for(int i=1;i<16;i++)next[i]=(next[i-1]+count[i-1])<<1;
                for(int i=0;i<256;i++){
                    int length0=lens[i];
                    if(length0==0)continue;
                    int code=next[length0]++,rev=0;
                    for(int j=0;j<length0;j++){rev=(rev<<1)|(code&1);code>>=1;}
                    codes[i]=rev;
                }
                for(;;){
                    int n=Int(r);Check(n<=raw.Length-q);
                    while(n-->0){
                        int c=raw[q++];Check(lens[c]>0);
                        w.Put(lens[c],codes[c]);
                    }
                    int same=Int(r);w.Segment(r);
                    if(same==0)break;
                    Check(same>=3&&same<=258);q+=same;
                }
            }
            Check(q==raw.Length);w.Seal();
            return w.result;
        }
        static int Number(byte[] z,int i) {
            return (z[i]<<24)|(z[i+1]<<16)|(z[i+2]<<8)|z[i+3];
        }
        static void Number(Stream s,uint val){
            s.WriteByte((byte)(val>>24));s.WriteByte((byte)(val>>16));
            s.WriteByte((byte)(val>>8));s.WriteByte((byte)val);
        }
        static readonly uint[] crcTable=CrcTable();
        static uint[] CrcTable() {
            var a=new uint[256];
            for(uint i=0;i<256;i++){
                uint x=i;
                for(int n=0;n<8;n++)x=((x&1)==0?0:0xedb88320u)^(x>>1);
                a[i]=x;
            }
            return a;
        }
        static uint Digest(uint c,byte[] b,int start,int count) {
            for(int i=start;i<start+count;i++)c=crcTable[(c^b[i])&255]^(c>>8);
            return c;
        }
        static int Predictor(int t,int a,int b,int c) {
            switch(t){
                case 0:return 0;
                case 1:return a;
                case 2:return b;
                case 3:return (a+b)>>1;
                case 4:
                    int d=a+b-c;
                    int x=Math.Abs(d-a),y=Math.Abs(d-b),z=Math.Abs(d-c);
                    return x<=y&&x<=z?a:y<=z?b:c;
                default:throw new InvalidDataException("지원하지 않는 PNG 필터입니다.");
            }
        }
        internal static byte[] Rebuild(byte[] src,BinaryReader r) {
            const int stride=8193,rows=2048;
            Check(Number(src,16)==2048&&Number(src,20)==rows&&src[24]==8&&src[25]==6&&src[28]==0);
            byte[] old;
            using(var compressed=new MemoryStream()){
                for(int i=8;i<src.Length;){
                    int n=Number(src,i);Check(n>=0&&n<=src.Length-i-12);
                    if(Number(src,i+4)==0x49444154)compressed.Write(src,i+8,n);
                    i+=n+12;
                }
                old=Inflate(compressed.ToArray());
            }
            Check(old.Length==rows*stride && r.ReadInt32()==old.Length);
            byte[] target=Read(r.BaseStream,old.Length);
            var filters=Read(r.BaseStream,rows);
            for(int y=0;y<rows;y++){
                int start=y*stride,filter=old[start];
                target[start]^=filters[y];
                for(int x=1;x<stride;x++){
                    int pos=start+x;
                    int a=x<=4?0:old[pos-4];
                    int b=y==0?0:old[pos-stride];
                    int c=x<=4||y==0?0:old[pos-stride-4];
                    old[pos]=unchecked((byte)(old[pos]+Predictor(filter,a,b,c)));
                    target[pos]^=unchecked((byte)(old[pos]-Predictor(filters[y],a,b,c)));
                }
            }
            var header=Read(r.BaseStream,r.ReadInt32());var end=Read(r.BaseStream,12);
            int count=r.ReadInt32();Check(count>0&&count<1024);
            int[] sizes=new int[count];
            for(int j=0;j<count;j++)sizes[j]=r.ReadInt32();
            byte[] z=Replay(target,r);
            using(var ms=new MemoryStream()){
                ms.Write(header,0,header.Length);int offset=0;
                var tag=Encoding.ASCII.GetBytes("IDAT");
                uint seed=Digest(0xffffffffu,tag,0,4);
                foreach(int n in sizes){
                    Check(n>=0&&n<=z.Length-offset);
                    Number(ms,(uint)n);ms.Write(tag,0,4);ms.Write(z,offset,n);
                    Number(ms,~Digest(seed,z,offset,n));offset+=n;
                }
                Check(offset==z.Length);ms.Write(end,0,12);return ms.ToArray();
            }
        }
    }
}
