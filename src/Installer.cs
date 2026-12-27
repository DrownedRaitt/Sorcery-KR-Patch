using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SorceryKR {
    internal static class Steam {
        public static string Name(int n){return n==2?"Sorcery!":"Sorcery! "+n;}
        public static string Caption(int n){return n==2?"1·2편":n+"편";}
        public static string Play(int n){return "Play"+n;}
        public static string Start(int n){return Caption(n)+" 시작.exe";}
        public static string Folder { get {return "Sorcery-KR-"+Pin.Version;} }
        public static string DefaultBase { get {return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);} }
        public static Dictionary<int,string> Find() {
            var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var found=new Dictionary<int,string>();
            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
            try{
                var user=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
                if(!string.IsNullOrWhiteSpace(user))roots.Add(user.Replace('/','\\'));
            }catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
            foreach(var root in roots.ToArray()){
                string list=Path.Combine(root,"steamapps","libraryfolders.vdf");
                try{
                    if(!File.Exists(list)||new FileInfo(list).Length>4*1024*1024)continue;
                    foreach(string row in File.ReadLines(list)){
                        var m=Regex.Match(row,"^\\s*\"path\"\\s+\"([^\"]+)\"");
                        if(m.Success)roots.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
                    }
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
            foreach(string root in roots){
                if(!Local(root))continue;
                for(int i=2;i<=4;i++){
                    string name=Name(i),dir=Path.Combine(root,"steamapps","common",name);
                    if(!found.ContainsKey(i)&&File.Exists(Path.Combine(dir,name+".exe")))found[i]=dir;
                }
            }
            return found;
        }
        public static bool Local(string s){
            if(string.IsNullOrWhiteSpace(s)||!Regex.IsMatch(s,@"^[A-Za-z]:[\\/]"))return false;
            try{ return new DriveInfo(s.Substring(0,1)).DriveType!=DriveType.Network; }
            catch(IOException){return false;}catch(ArgumentException){return false;}
        }
        public static string Full(string s) {
            Pin.Need(Local(s),"로컬 드라이브의 폴더를 선택해 주세요.");
            string t=Path.GetFullPath(s).TrimEnd('\\');
            return t.Length==2?t+"\\":t;
        }
        public static bool Under(string path,string root){
            return (Path.GetFullPath(path).TrimEnd('\\')+"\\").StartsWith(Path.GetFullPath(root).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
        }
        public static void NoLinks(string dir){
            for(DirectoryInfo info=new DirectoryInfo(dir);info!=null;info=info.Parent)
                Pin.Need(!info.Exists||(info.Attributes&FileAttributes.ReparsePoint)==0,"저장 위치에 연결 폴더가 있습니다. 로컬의 다른 폴더를 골라 주세요.");
        }
    }
    internal sealed class FontChoice {
        internal readonly string Regular,Bold,Sans,SansBold;
        public readonly bool HasBook;
        static string Face(string root,string name) {
            var p=Path.Combine(root,name);
            return File.Exists(p)?p:null;
        }
        internal FontChoice(bool standardOnly) {
            var dir=Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            if(string.Equals(dir,@"C:\Windows\Fonts",StringComparison.OrdinalIgnoreCase))dir=@"C:\WINDOWS\Fonts";
            Sans=Face(dir,"malgun.ttf");
            SansBold=Face(dir,"malgunbd.ttf");
            Pin.Need(Sans!=null&&SansBold!=null,"Windows의 맑은 고딕과 굵은 글꼴을 찾지 못했습니다. 한국어 글꼴을 설치한 뒤 다시 시도해 주세요.");
            if(!standardOnly){
                Regular=Face(dir,"KoPubWorld Batang Medium.ttf");
                Bold=Face(dir,"KoPubWorld Batang Bold.ttf");
                HasBook=Regular!=null&&Bold!=null;
            }
            if(!HasBook){Regular=Sans;Bold=SansBold;}
        }
        public byte[] Configure(byte[] stock) {
            string s=new UTF8Encoding(false,true).GetString(stock);
            const string root=@"C:\WINDOWS\Fonts\";
            return Encoding.UTF8.GetBytes(s.Replace(root+"KoPubWorld Batang Medium.ttf",Regular)
                 .Replace(root+"KoPubWorld Batang Bold.ttf",Bold)
                 .Replace(root+"malgunbd.ttf",SansBold).Replace(root+"malgun.ttf",Sans));
        }
        public string Description {get{return HasBook?"KoPubWorld 바탕과 맑은 고딕":"맑은 고딕";}}
    }
    internal static class Upstream {
        public static byte[] Read(string localFile,bool download,Action stop,Action<long> show) {
            const int expected=17432608;
            byte[] data;
            if(!string.IsNullOrWhiteSpace(localFile)){
                Pin.Need(Steam.Local(localFile)&&File.Exists(localFile)&&new FileInfo(localFile).Length==expected,
                    "SorceryFontHook.zip을 확인해 주세요. 2026년 12월 18일판의 전체 패키지가 필요합니다.");
                using(var input=File.OpenRead(localFile))data=Raster.Read(input,expected);
            }else{
                Pin.Need(download,"공식 SorceryFontHook.zip을 선택하거나 GitHub에서 받기를 선택해 주세요.");
                data=Fetch(expected,stop,show);
            }
            Pin.Need(data.Length==expected&&Pin.Digest(data)==Pin.Hook,
                "후커의 SHA-256 값이 다릅니다. 지정한 원본 SorceryFontHook.zip을 받아 주세요.");
            return data;
        }
        static byte[] Fetch(int expected,Action stop,Action<long> show) {
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            var url=new Uri(Pin.Download);
            for(int step=0;step<5;step++){
                stop();
                Pin.Need(url.Scheme=="https"&&url.IsDefaultPort&&string.IsNullOrEmpty(url.UserInfo)&&
                    (url.Host=="github.com"||url.Host=="release-assets.githubusercontent.com"||url.Host=="objects.githubusercontent.com"),
                    "다운로드 위치를 확인할 수 없습니다. 안내된 원본 ZIP을 직접 골라 주세요.");
                var req=(HttpWebRequest)WebRequest.Create(url);
                req.AllowAutoRedirect=false;req.Method="GET";req.UserAgent="Sorcery-KR/"+Pin.Version;
                req.Timeout=20000;req.ReadWriteTimeout=20000;req.UseDefaultCredentials=false;
                using(var res=(HttpWebResponse)req.GetResponse()){
                    int status=(int)res.StatusCode;
                    if(status>=300&&status<400){
                        string next=res.Headers["Location"];
                        Pin.Need(!string.IsNullOrEmpty(next),"후커 다운로드 위치를 확인할 수 없습니다.");
                        url=new Uri(url,next);continue;
                    }
                    Pin.Need(status==200&&(res.ContentLength<0||res.ContentLength==expected),
                         "후커 버전 또는 파일 크기가 달라졌습니다. 원본 ZIP을 직접 선택해 주세요.");
                    using(var body=res.GetResponseStream()){
                        byte[] result=new byte[expected];int at=0;
                        while(at<expected){
                            stop();
                            int n=body.Read(result,at,Math.Min(65536,expected-at));
                            if(n<=0)throw new EndOfStreamException("후커를 끝까지 받지 못했습니다.");
                            at+=n;show(at);
                        }
                        Pin.Need(body.ReadByte()==-1,"후커 파일 크기가 다릅니다.");
                        return result;
                    }
                }
            }
            throw new IOException("다운로드 위치가 여러 번 바뀌었습니다. 후커 파일을 직접 선택해 주세요.");
        }
    }

    // All writes go to a fresh sibling of the requested destination. We keep
    // a list of files this attempt actually created, including partial writes.
    internal sealed class NewFolder : IDisposable {
        readonly string final;
        readonly string temp;
        readonly List<string> created=new List<string>();
        bool committed;
        public NewFolder(string parent,string output) {
            Steam.NoLinks(parent);
            final=output;
            temp=Path.Combine(parent,"Sorcery-preparing-"+Guid.NewGuid().ToString("N").Substring(0,16));
            Pin.Need(!Directory.Exists(temp)&&!File.Exists(temp),"임시 폴더가 이미 사용 중입니다.");
            Directory.CreateDirectory(temp);Steam.NoLinks(temp);
        }
        public string PathOf(string rel){return Pin.Join(temp,rel);}
        public FileStream Create(string rel){
            var p=PathOf(rel);var folder=Path.GetDirectoryName(p);
            Directory.CreateDirectory(folder);Steam.NoLinks(folder);
            var fs=new FileStream(p,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072);
            created.Add(p);return fs;
        }
        public void Add(string rel,byte[] data){
            using(var fs=Create(rel))fs.Write(data,0,data.Length);
        }
        public void Commit(){
            Steam.NoLinks(temp);
            Pin.Need(!Directory.Exists(final)&&!File.Exists(final),"같은 이름의 대상이 생겼습니다. 새 위치를 골라 주세요.");
            Directory.Move(temp,final);committed=true;
        }
        public void Dispose(){
            if(committed)return;
            var dirs=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var p in created){
                try{
                    string d=Path.GetDirectoryName(p);
                    Steam.NoLinks(d);
                    if(Steam.Under(p,temp)&&File.Exists(p)&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)==0)
                        File.Delete(p);
                    while(Steam.Under(d,temp)){dirs.Add(d);d=Path.GetDirectoryName(d);}
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
            dirs.Add(temp);
            foreach(var d in dirs.OrderByDescending(x=>x.Length)){
                try{Steam.NoLinks(d);Directory.Delete(d,false);}
                catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
    internal sealed class Options {
        public readonly Dictionary<int,string> Games=new Dictionary<int,string>();
        public string Distribution,Parent,HookFile;
        public bool UseNetwork,OnlySans;
        public string Destination {get{return Path.Combine(Steam.Full(Parent),Steam.Folder);}}
    }
    internal class Installer {
        readonly Options cfg;
        readonly Action<int,string> report;
        readonly Action stop;
        readonly FontChoice fonts;
        public string Fonts {get{return fonts.Description;}}
        public const string Readme="먼저 읽어주세요.txt";
        public Installer(Options setup,Action<int,string> progress,Action checkStop){
            cfg=setup;report=progress;stop=checkStop;fonts=new FontChoice(cfg.OnlySans);
        }
        static string Display(Plan row){return Steam.Caption(row.Group)+"  ·  "+Path.GetFileName(row.Out);}
        internal void CheckDestination(long length) {
            Pin.Need(cfg.Games.Count>0&&cfg.Games.Keys.All(g=>g>=2&&g<=4),"설치할 작품을 선택해 주세요.");
            string dest=cfg.Destination,baseFolder=Steam.Full(cfg.Parent);
            Pin.Need(Directory.Exists(baseFolder),"한글판을 만들 위치가 없습니다. 기존 폴더를 하나 골라 주세요.");
            Pin.Need(baseFolder.Length<134,"경로가 너무 깁니다. 더 짧은 위치를 골라 주세요.");
            Pin.Need(!Directory.Exists(dest)&&!File.Exists(dest),"그 위치에 같은 이름의 한글판이 있습니다. 다른 위치를 선택해 주세요.");
            Steam.NoLinks(baseFolder);
            var profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"inkle");
            Pin.Need(!Steam.Under(dest,profile) && dest.IndexOf("\\steamapps\\",StringComparison.OrdinalIgnoreCase)<0 &&
                !Steam.Under(dest,cfg.Distribution),"Steam, 저장 폴더와 설치 파일 폴더 밖의 새 위치를 골라 주세요.");
            foreach(var pair in cfg.Games){
                string root=Steam.Full(pair.Value);
                Pin.Need(!Steam.Under(dest,root),"원본 게임 폴더 밖에 한글판을 만들어 주세요.");
                Pin.Need(File.Exists(Path.Combine(root,Steam.Name(pair.Key)+".exe")),Steam.Caption(pair.Key)+" 원본 폴더에서 "+Steam.Name(pair.Key)+".exe를 찾지 못했습니다.");
            }
            var volume=new DriveInfo(Path.GetPathRoot(dest));
            Pin.Need(volume.AvailableFreeSpace>length+134217728L,"여유 공간이 부족합니다. 선택한 작품의 전체 크기보다 128MB 이상 여유가 필요합니다.");
        }
        static Stream Source(Options o,Plan p,ZipArchive hook){
            if(p.Origin=="S"){
                string f=Pin.Join(o.Games[p.Group],p.Source);
                if(!File.Exists(f))throw new FileNotFoundException(Display(p)+" 파일이 없습니다. Steam에서 설치 파일을 확인해 주세요.");
                return new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read,128*1024);
            }
            return new MemoryStream(p.Origin=="H"?Bundle.Entry(hook,p.Source,p.InSize):new byte[0],false);
        }
        static void CheckInput(Stream f,Plan p){
            Pin.Need(f.Length==p.InSize && Pin.Digest(f)==p.FromHash,
                Display(p)+" 파일이 지원하는 버전과 다릅니다. 기존 모드가 없는 원본 폴더를 선택해 주세요.");
            f.Position=0;
        }
        static bool Config(Plan p){return p.Out.EndsWith("/mods/SorceryFontHook.ini",StringComparison.Ordinal)&&p.Origin=="K";}
        static byte[] Guide() {
            using(var s=typeof(Installer).Assembly.GetManifestResourceStream("Guide"))
                return Raster.Read(s,(int)s.Length);
        }
        public void Install() {
            stop();report(0,"한글 패치를 검사하고 있습니다.");
            using(var b=new Bundle(cfg.Distribution)){
                var selected=b.Files.Where(p=>cfg.Games.ContainsKey(p.Group)).ToList();
                long length=selected.Sum(p=>(long)p.Length);
                CheckDestination(length);
                int step=0;
                foreach(var p in selected.Where(p=>p.Origin=="S")){
                    stop();report(2+step++*11/selected.Count,"원본 확인  ·  "+Display(p));
                    using(var input=Source(cfg,p,null))CheckInput(input,p);
                }
                report(13,string.IsNullOrWhiteSpace(cfg.HookFile)?"GitHub에서 후커를 받고 있습니다.":"후커 ZIP을 확인하고 있습니다.");
                var payload=Upstream.Read(cfg.HookFile,cfg.UseNetwork,stop,n=>report(13+(int)(n*6/17432608),"공식 후커 다운로드"));
                stop();
                using(var hook=new ZipArchive(new MemoryStream(payload,false),ZipArchiveMode.Read,false,Encoding.UTF8))
                using(var fresh=new NewFolder(Steam.Full(cfg.Parent),cfg.Destination)){
                    try{
                        long total=0;
                        foreach(var p in selected){
                            stop();
                            string name=Display(p);
                            int at=19+(int)(total*78/length);
                            report(at,"한글판 만들기  ·  "+name);
                            string file=fresh.PathOf(p.Out);
                            string expected=p.Hash;
                            using(var src=Source(cfg,p,hook)){
                                CheckInput(src,p);
                                if(Config(p)){
                                    using(var mem=new MemoryStream()){
                                        b.Write(p,src,mem,stop);
                                        var baseConfig=mem.ToArray();
                                        Pin.Need(Pin.Digest(baseConfig)==p.Hash,"글꼴 설정 파일을 확인하지 못했습니다.");
                                        var local=fonts.Configure(baseConfig);
                                        expected=Pin.Digest(local);
                                        fresh.Add(p.Out,local);
                                    }
                                }else{
                                    using(var dst=fresh.Create(p.Out)){
                                        b.Write(p,src,dst,()=>{
                                            stop();
                                            int next=19+(int)((total+dst.Position)*78/length);
                                            if(next>at){at=next;report(at,"한글판 만들기  ·  "+name);}
                                        });
                                    }
                                }
                            }
                            stop();
                            Pin.Need(Pin.FileHash(file)==expected,"만든 파일이 기준과 다릅니다. "+name);
                            b.Verified(p,file);total+=p.Length;
                        }
                        report(98,"안내문과 마지막 파일을 확인하고 있습니다.");
                        var text=Guide();fresh.Add(Readme,text);
                        Pin.Need(Pin.FileHash(fresh.PathOf(Readme))==Pin.Digest(text),"안내문을 확인하지 못했습니다.");
                        stop();
                        b.EndCopy();
                        fresh.Commit();
                    }finally{b.EndCopy();}
                }
            }
            report(100,"한글판을 만들었습니다.");
        }
        public int Verify(string folder) {
            var root=Steam.Full(folder);
            using(var b=new Bundle(cfg.Distribution)){
                var rows=b.Files.Where(p=>Directory.Exists(Pin.Join(root,Steam.Play(p.Group)))||
                      File.Exists(Pin.Join(root,Steam.Start(p.Group)))).ToList();
                Pin.Need(rows.Count>0,"시작 파일이 들어 있는 한글판 폴더를 지정해 주세요.");
                int idx=0;
                foreach(var p in rows){
                    stop();report(100*idx++/rows.Count,"설치 확인  ·  "+Display(p));
                    var filename=Pin.Join(root,p.Out);
                    Pin.Need(File.Exists(filename),"필요한 파일이 없습니다. "+Display(p));
                    var sha=Pin.FileHash(filename);
                    bool ok=sha==p.Hash;
                    if(Config(p)&&!ok){
                        using(var input=new MemoryStream())using(var output=new MemoryStream()){
                            b.Write(p,input,output,stop);
                            foreach(bool standard in new[]{false,true})
                                if(Pin.Digest(new FontChoice(standard).Configure(output.ToArray()))==sha)ok=true;
                        }
                    }
                    Pin.Need(ok,"배포판과 다른 파일입니다. "+Display(p));
                }
                report(100,"실행에 필요한 파일이 모두 일치합니다.");
                return rows.Count;
            }
        }
    }
}
