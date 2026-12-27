using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace SorceryKR {
    internal static class Pin {
        public const string Version="1.0.0";
        public const string Archive="9a0a09ab81ea8e82d22f6bc4ab35eae2f5361e1820dfa72b96185d842aae8508";
        public const string Catalog="4623b61cb6657cc4f998460b2f61c80ef456df2708faa6de24f363d13610e3e3";
        public const string Codec="034a0460592c69344053823f09e28bc00964a4708fbe61220631df999ff209bc";
        public const string Hook="a61be5005cb84c7f5c25b7cc9a364e7de2d9e8e29ecaee4f5d82c5e6624e2c34";
        public const string Download="https://github.com/psychommuhalo/SorceryFontHook/releases/download/release-2026-12-18/SorceryFontHook.zip";
        public static void Need(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
        public static string Digest(Stream input) {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
        }
        public static string Digest(byte[] data){using(var s=new MemoryStream(data,false))return Digest(s);}
        public static string FileHash(string path){using(var s=File.OpenRead(path))return Digest(s);}
        public static FileStream Open(string path,string sha) {
            if(!File.Exists(path))throw new FileNotFoundException("압축을 모두 풀고 다시 실행해 주세요. 찾을 수 없는 파일은 "+Path.GetFileName(path)+"입니다.");
            var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            try {
                Need(Digest(f)==sha,Path.GetFileName(path)+"의 검증에 실패했습니다. 공식 배포 ZIP을 다시 받아 새 폴더에 풀어 주세요.");
                f.Position=0;return f;
            }catch{f.Dispose();throw;}
        }
        public static string Join(string root,string rel){
            Need(rel.Length>0 && !Path.IsPathRooted(rel) && !rel.Contains("\\") && !rel.Contains(":") &&
              rel.Split('/').All(x=>x.Length!=0 && x!=".." && x!="." && !x.EndsWith(" ") && !x.EndsWith(".")),
              "상대 경로가 올바르지 않습니다.");
            string baseName=Path.GetFullPath(root).TrimEnd('\\')+"\\";
            string full=Path.GetFullPath(Path.Combine(baseName,rel));
            Need(full.StartsWith(baseName,StringComparison.OrdinalIgnoreCase),"작업 폴더의 범위를 벗어났습니다.");
            return full;
        }
    }

    internal sealed class Codec : IDisposable {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr LoadLibraryExW(string file,IntPtr h,uint mode);
        [DllImport("kernel32.dll",CharSet=CharSet.Ansi,ExactSpelling=true,SetLastError=true)]
        static extern IntPtr GetProcAddress(IntPtr h,string name);
        [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr h);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int Expand(byte[] src,int size,[Out] byte[] dst,int cap);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int Pack(byte[] src,int size,[Out] byte[] dst,int cap,int level);
        FileStream file;
        IntPtr library;
        Expand expand;
        Pack pack;
        public Codec(string path){
            try {
                path=Path.GetFullPath(path);
                file=Pin.Open(path,Pin.Codec);
                // LOAD_LIBRARY_SEARCH_SYSTEM32 limits where native imports are resolved.
                library=LoadLibraryExW(path,IntPtr.Zero,0x800);
                Pin.Need(library!=IntPtr.Zero,"그림 변환 모듈을 열 수 없습니다. Windows 64비트에서 실행해 주세요.");
                expand=(Expand)Marshal.GetDelegateForFunctionPointer(GetProcAddress(library,"ExpandAtlas"),typeof(Expand));
                pack=(Pack)Marshal.GetDelegateForFunctionPointer(GetProcAddress(library,"PackResource"),typeof(Pack));
            }catch{Dispose();throw;}
        }
        public void Dispose(){
            if(library!=IntPtr.Zero){FreeLibrary(library);library=IntPtr.Zero;}
            if(file!=null){file.Dispose();file=null;}
        }
        public byte[] Texture(byte[] raw,int len){
            var data=new byte[len];
            Pin.Need(expand(raw,raw.Length,data,len)==len,"원본 그림을 읽지 못했습니다.");
            return data;
        }
        public byte[] Encode(byte[] data,int bytes,int level){
            byte[] dest=new byte[bytes];
            Pin.Need(pack(data,data.Length,dest,bytes,level)==bytes,"리소스 압축 결과가 기준과 다릅니다.");
            return dest;
        }
    }

    internal sealed class Plan {
        public int Group, InSize,Length;
        public string Out,Origin,Source,FromHash,Hash;
        public List<string[]> Runs=new List<string[]>();
        public Plan(string[] f){
            Pin.Need(f.Length==9,"파일 목록이 손상되었습니다.");
            Group=int.Parse(f[1],CultureInfo.InvariantCulture);
            Out=f[2];Origin=f[3];Source=f[4];InSize=int.Parse(f[5],CultureInfo.InvariantCulture);
            FromHash=f[6];Length=int.Parse(f[7],CultureInfo.InvariantCulture);Hash=f[8];
            Pin.Need(Group>=2&&Group<=4&&(Origin=="H"||Origin=="K"||Origin=="S")&&InSize>=0&&Length>0,"지원하지 않는 패치입니다.");
        }
    }
    internal sealed class Bundle : IDisposable {
        FileStream raw;
        ZipArchive zip;
        Codec codec;
        readonly byte[] buffer=new byte[128*1024];
        public List<Plan> Files=new List<Plan>();
        public Bundle(string folder) {
            try{
                raw=Pin.Open(Path.Combine(folder,"Sorcery.skp"),Pin.Archive);
                zip=new ZipArchive(raw,ZipArchiveMode.Read,true,Encoding.UTF8);
                Pin.Need(zip.Entries.Count==595,"패치를 끝까지 받지 못했습니다.");
                codec=new Codec(Path.Combine(folder,"support","sorcery-codec.dll"));
                byte[] catalog=Entry(zip,"catalog",-1);
                Pin.Need(Pin.Digest(catalog)==Pin.Catalog,"패치 대상 목록이 일치하지 않습니다.");
                var rows=new UTF8Encoding(false,true).GetString(catalog).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries);
                Pin.Need(rows[0]=="SORCERY-KO-1","다른 형식의 한글 패치입니다.");
                Plan last=null;
                foreach(string line in rows.Skip(1)){
                    string[] f=line.Split('\t');
                    if(f[0]=="F"){last=new Plan(f);Files.Add(last);}
                    else last.Runs.Add(f);
                }
                Pin.Need(Files.Count==110 && Files.Select(r=>r.Out).Distinct(StringComparer.OrdinalIgnoreCase).Count()==110,
                    "패치에 중복되거나 빠진 파일이 있습니다.");
            }catch{Dispose();throw;}
        }
        public void Dispose(){
            EndCopy();
            if(codec!=null)codec.Dispose();
            if(zip!=null)zip.Dispose();
            if(raw!=null)raw.Dispose();
        }
        public static byte[] Entry(ZipArchive z,string key,int size){
            var item=z.GetEntry(key);
            Pin.Need(item!=null && item.Length>0 && item.Length<=48*1024*1024 && (size==-1||item.Length==size),
                     "파일이 없거나 크기가 다릅니다. "+key);
            using(var s=item.Open())return Raster.Read(s,checked((int)item.Length));
        }
        static byte[] Change(byte[] baseData,BinaryReader r){
            int n=r.ReadInt32();
            Pin.Need(n>0&&n<32*1024*1024,"잘못된 수정 크기입니다.");
            var dest=new byte[n];int offset=0;
            while(offset<n){
                int len=r.ReadInt32();
                Pin.Need(len!=0 && Math.Abs(len)<=n-offset,"수정 범위를 벗어났습니다.");
                if(len<0){
                    len=-len;
                    Pin.Need(r.Read(dest,offset,len)==len,"한글 데이터가 잘렸습니다.");
                }else{
                    int pos=r.ReadInt32();
                    Buffer.BlockCopy(baseData,pos,dest,offset,len);
                }
                offset+=len;
            }
            return dest;
        }
        static void Xor(byte[] src,byte[] patch){
            Pin.Need(src.Length==patch.Length,"원본 데이터의 길이가 다릅니다.");
            for(int i=0;i<src.Length;i++)src[i]^=patch[i];
        }
        byte[] Rebuild(string type,byte[] src,byte[] patch,int size){
            using(var rd=new BinaryReader(new MemoryStream(patch,false))){
                byte[] modified;
                switch(type){
                    case "new":return patch;
                    case "xor":Xor(src,patch);return src;
                    case "atlas":
                    case "atlas6":
                        modified=codec.Texture(src,patch.Length);Xor(modified,patch);
                        return type=="atlas6"?codec.Encode(modified,size,6):modified;
                    case "data9":modified=codec.Encode(Change(Raster.Inflate(src),rd),size,9);break;
                    case "delta":modified=Change(src,rd);break;
                    case "png":modified=Raster.Rebuild(src,rd);break;
                    case "trace":modified=Raster.Replay(Change(Raster.Inflate(src),rd),rd);break;
                    default:throw new InvalidDataException("알 수 없는 패치 구성 요소입니다.");
                }
                Pin.Need(rd.BaseStream.Position==patch.Length,"수정 자료를 끝까지 읽지 못했습니다.");
                return modified;
            }
        }
        static int N(string x){return int.Parse(x,NumberStyles.None,CultureInfo.InvariantCulture);}
        public void Write(Plan file,Stream input,Stream output,Action cancel) {
            var jobs=new Dictionary<string[],System.Threading.Tasks.Task<byte[]>>();
            var slots=Math.Max(1,Math.Min(4,Environment.ProcessorCount/2));
            var todo=new Queue<string[]>(file.Runs.Where(r=>r[0]=="P" && r[5]=="atlas6" && !HasCopy(r)));
            Action schedule=()=>{
                while(jobs.Count<slots && todo.Count>0){
                    cancel();
                    var spec=todo.Dequeue();
                    input.Position=N(spec[1]);
                    var stock=Raster.Read(input,N(spec[2]));
                    var delta=Entry(zip,spec[4],N(spec[6]));
                    jobs.Add(spec,System.Threading.Tasks.Task.Run(()=>Rebuild("atlas6",stock,delta,N(spec[3]))));
                }
            };
            try{
              schedule();
              foreach(string[] row in file.Runs){
                cancel();
                int offset=N(row[1]),length=N(row[2]);
                input.Position=offset;
                switch(row[0]){
                    case "Z":
                        Pin.Need(length<=65536,"과도한 여백입니다.");
                        output.Write(new byte[length],0,length);break;
                    case "C":
                        while(length>0){
                            cancel();
                            int n=input.Read(buffer,0,Math.Min(buffer.Length,length));
                            if(n==0)throw new EndOfStreamException(file.Source);
                            output.Write(buffer,0,n);length-=n;
                        }
                        break;
                    case "P":
                        int expected=N(row[3]);
                        byte[] data;
                        if(HasCopy(row)){
                            // Reuse a previously verified spellbook page across volumes.
                            previous.Position=pages[row[4]];
                            data=Raster.Read(previous,expected);
                        }else if(jobs.ContainsKey(row)){
                            data=jobs[row].GetAwaiter().GetResult();
                            jobs.Remove(row);
                            schedule();
                            if(previous==null)pages[row[4]]=output.Position;
                        }else{
                            var piece=Entry(zip,row[4],N(row[6]));
                            data=Rebuild(row[5],Raster.Read(input,length),piece,expected);
                        }
                        Pin.Need(data.Length==expected,"파일 길이가 일치하지 않습니다. "+file.Out);
                        output.Write(data,0,data.Length);
                        break;
                    default:throw new InvalidDataException("지원하지 않는 수정 방식입니다.");
                }
              }
              Pin.Need(output.Position==file.Length,"조립한 파일 크기가 다릅니다. "+file.Out);
            }finally{
                // The decoder must remain loaded until its last worker exits.
                foreach(var job in jobs.Values)try{job.Wait();}catch(AggregateException){}
            }
        }
        FileStream previous;
        readonly Dictionary<string,long> pages=new Dictionary<string,long>();
        bool HasCopy(string[] row){return previous!=null && row[5]=="atlas6" && pages.ContainsKey(row[4]);}
        public void Verified(Plan p,string filename){
            if(previous==null && p.Source=="common.obb" && pages.Count>0)previous=File.OpenRead(filename);
        }
        public void EndCopy(){
            if(previous!=null)previous.Dispose();
            previous=null;pages.Clear();
        }
    }
}
