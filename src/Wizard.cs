using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly:AssemblyTitle("소서리 한글 패치")]
[assembly:AssemblyProduct("Sorcery! Korean Fan Patch")]
[assembly:AssemblyCompany("DrownedRaitt")]
[assembly:AssemblyDescription("소서리 1~4편 비공식 한국어 패치 설치 도구")]
[assembly:AssemblyFileVersion("1.0.0.0")]
[assembly:AssemblyVersion("1.0.0.0")]
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace SorceryKR {
    internal sealed class Banner : Control {
        internal static readonly Color Night=Color.FromArgb(20,39,43);
        internal static readonly Color Brass=Color.FromArgb(233,191,119);
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(Night);
            using(Pen line=new Pen(Color.FromArgb(56,Brass),1))
            using(Pen accent=new Pen(Brass,1.2f))
            using(SolidBrush bright=new SolidBrush(Brass))
            using(SolidBrush dim=new SolidBrush(Color.FromArgb(68,96,93))){
                g.TranslateTransform(57,48);
                for(int r=22;r<=35;r+=7)g.DrawEllipse(r==29?accent:line,-r,-r,2*r,2*r);
                for(int i=0;i<32;i++){
                    g.DrawLine(i%4==0?accent:line,0,-25,0,-29);
                    g.RotateTransform(11.25f);
                }
                for(int i=0;i<8;i++){
                    int edge=i%2==0?-33:-18;
                    g.FillPolygon(bright,new[]{new PointF(0,edge),new PointF(-5,-4),new PointF(0,0)});
                    g.FillPolygon(dim,new[]{new PointF(0,edge),new PointF(5,-4),new PointF(0,0)});
                    g.RotateTransform(45);
                }
                g.FillEllipse(bright,-3,-3,6,6);
                g.ResetTransform();
                g.TranslateTransform(Width-90,126);
                for(int i=70;i<235;i+=14)g.DrawEllipse(line,-i,-i,i*2,i*2);
                for(int k=0;k<24;k++){g.DrawLine(line,0,0,0,-246);g.RotateTransform(15);}
                g.ResetTransform();
            }
            using(var small=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var large=new Font("Malgun Gothic",25,FontStyle.Bold,GraphicsUnit.Pixel)){
                TextRenderer.DrawText(g,"S O R C E R Y !     /     K O R E A N   P A T C H",small,new Point(107,20),Brass);
                TextRenderer.DrawText(g,"소서리  한글 패치",large,new Point(103,39),Color.FromArgb(250,244,221));
                TextRenderer.DrawText(g,"STEAM  |  WINDOWS    ·    v"+Pin.Version,small,new Point(Width-219,40),Brass);
            }
        }
    }
    internal sealed class Wizard : Form {
        static readonly Color Paper=Color.FromArgb(249,247,239);
        static readonly Color Ink=Color.FromArgb(25,50,50);
        static readonly Color Accent=Color.FromArgb(15,89,80);
        static readonly Color Muted=Color.FromArgb(76,92,89);
        static readonly Color Error=Color.FromArgb(153,50,31);
        const int Width0=796,Height0=680;
        readonly Font normal=new Font("Malgun Gothic",14,FontStyle.Regular,GraphicsUnit.Pixel);
        readonly Font strong=new Font("Malgun Gothic",14,FontStyle.Bold,GraphicsUnit.Pixel);
        readonly Font small=new Font("Malgun Gothic",13,FontStyle.Regular,GraphicsUnit.Pixel);
        readonly Font title=new Font("Malgun Gothic",17,FontStyle.Bold,GraphicsUnit.Pixel);
        readonly Panel sheet=new Panel();
        readonly List<Control> settings=new List<Control>();
        readonly Dictionary<int,TextBox> dirs=new Dictionary<int,TextBox>();
        readonly Dictionary<int,CheckBox> check=new Dictionary<int,CheckBox>();
        readonly string distribution;
        Label status,pathNote,fontHint;
        TextBox parent,hook;
        CheckBox download,plain;
        Button primary,verify,pickHook;
        ProgressBar progress;
        CancellationTokenSource pending;
        string doneFolder;
        string lastZip="";
        int lastPercent;
        public Wizard(string dir) {
            distribution=dir;
            Text="소서리 한글 패치  ·  "+Pin.Version;
            Font=normal;ForeColor=Ink;BackColor=Paper;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;ShowInTaskbar=true;
            var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if(icon!=null)Icon=icon;
            var screen=Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize=new Size(Math.Min(Width0+(screen.Height<735?20:0),Math.Max(450,screen.Width-32)),Math.Min(Height0,Math.Max(420,screen.Height-54)));
            AutoScroll=true;
            sheet.SetBounds(0,0,Width0,Height0);
            sheet.BackColor=Paper;Controls.Add(sheet);
            var banner=new Banner();banner.SetBounds(0,0,Width0,96);sheet.Controls.Add(banner);
            Section("01   설치할 작품",116);
            LabelAt("체크한 작품의 Steam 원본을 읽습니다. 원본 파일과 저장은 그대로 둡니다.",245,116,522,28,small,Muted);
            var hits=Steam.Find();
            for(int n=2;n<=4;n++){
                int g=n,y=154+(g-2)*38;
                var c=Check(Steam.Caption(g),30,y,94,hits.ContainsKey(g));
                var box=Box(129,y+1,544,hits.ContainsKey(g)?hits[g]:"",Steam.Caption(g)+" 원본 폴더");
                var find=Btn("찾기",681,y-1,86,31,false);
                check[g]=c;dirs[g]=box;
                c.CheckedChanged+=delegate{RefreshStatus();};
                find.Click+=delegate{if(PickFolder(box,"원본 "+Steam.Name(g)+".exe가 있는 폴더를 선택하세요."))c.Checked=true;};
                box.TextChanged+=delegate{RefreshStatus();};
            }
            Rule(276);
            Section("02   글꼴 도구",288);
            var zip=Path.Combine(dir,"SorceryFontHook.zip");
            bool have=File.Exists(zip);
            if(have)lastZip=zip;
            download=Check("GitHub에서 받기  ·  17.4 MB",245,288,260,!have);
            LabelAt("SorceryFontHook   /   2026.12.18",504,288,263,27,small,Muted,ContentAlignment.MiddleRight);
            hook=Box(31,327,642,have?zip:"","후커 ZIP 위치");
            pickHook=Btn("ZIP 선택",681,325,86,31,false);
            pickHook.Click+=delegate{
                using(var picker=new OpenFileDialog()){
                    picker.Title="후커의 전체 배포 ZIP 선택";picker.Filter="ZIP 파일 (*.zip)|*.zip";picker.CheckFileExists=true;
                    if(picker.ShowDialog(this)==DialogResult.OK){lastZip=picker.FileName;download.Checked=false;hook.Text=lastZip;RefreshStatus();}
                }
            };
            download.CheckedChanged+=delegate{
                if(download.Checked)lastZip=hook.Text;
                else hook.Text=lastZip;
                RefreshStatus();
            };
            plain=Check("맑은 고딕만 사용",30,361,188,false);
            fontHint=LabelAt("",245,361,522,28,small,Muted);
            plain.CheckedChanged+=delegate{RefreshStatus();};
            Rule(399);
            Section("03   한글판 위치",412);
            LabelAt("선택한 위치 안에 새 폴더를 만듭니다.",245,412,522,27,small,Muted);
            parent=Box(31,451,642,Steam.DefaultBase,"한글판을 만들 상위 폴더");
            var pick=Btn("변경",681,449,86,31,false);
            pick.Click+=delegate{PickFolder(parent,"한글판 폴더를 새로 만들 위치를 선택하세요.");};
            parent.TextChanged+=delegate{RefreshStatus();};
            pathNote=LabelAt("",29,483,740,28,small,Muted);
            Rule(522);
            status=LabelAt("",29,536,740,42,normal,Ink);
            progress=new ProgressBar();progress.SetBounds(31,583,735,8);
            progress.Style=ProgressBarStyle.Continuous;progress.Minimum=0;progress.Maximum=100;sheet.Controls.Add(progress);
            verify=Btn("설치 확인",30,611,128,44,false,false);
            primary=Btn("한글판 만들기",559,611,208,44,true,false);
            var link=Btn("사용 안내",168,611,110,44,false,false);
            link.Click+=delegate{
                var guide=Path.Combine(distribution,"INSTALL.ko.txt");
                if(File.Exists(guide))OpenFolderOrGuide(guide);else Note("먼저 패치 ZIP의 압축을 모두 풀어 주세요.",true);
            };
            primary.Click+=delegate{
                if(pending!=null){pending.Cancel();Note("진행 중인 단계를 마치고 임시 파일을 정리합니다.",false);return;}
                if(doneFolder!=null){OpenFolderOrGuide(doneFolder);return;}
                Go(null);
            };
            verify.Click+=delegate{
                using(var picker=new FolderBrowserDialog()){
                    picker.Description="‘시작’ 파일이 들어 있는 한글판 폴더를 선택하세요.";
                    picker.ShowNewFolderButton=false;
                    if(doneFolder!=null)picker.SelectedPath=doneFolder;
                    else if(Directory.Exists(parent.Text))picker.SelectedPath=parent.Text;
                    if(picker.ShowDialog(this)==DialogResult.OK)Go(picker.SelectedPath);
                }
            };
            FormClosing+=delegate(object sender,FormClosingEventArgs e){
                if(pending!=null){e.Cancel=true;pending.Cancel();Note("설치를 중지하고 있습니다. 정리가 끝난 뒤 닫아 주세요.",false);}
            };
            AcceptButton=primary;
            RefreshStatus();
        }
        void Rule(int y){
            var p=new Panel();p.SetBounds(31,y,735,1);p.BackColor=Color.FromArgb(207,210,195);sheet.Controls.Add(p);
        }
        void Section(string label,int y){LabelAt(label,28,y,212,28,title,Accent);}
        Label LabelAt(string text,int x,int y,int w,int h,Font f,Color color,ContentAlignment align=ContentAlignment.MiddleLeft) {
            var c=new Label {Text=text,TextAlign=align,Font=f,ForeColor=color,UseMnemonic=false,AutoEllipsis=true};
            c.SetBounds(x,y,w,h);sheet.Controls.Add(c);return c;
        }
        CheckBox Check(string text,int x,int y,int width,bool on){
            var c=new CheckBox{Checked=on,Text=text,Font=strong,Cursor=Cursors.Hand};
            c.SetBounds(x,y,width,28);sheet.Controls.Add(c);settings.Add(c);return c;
        }
        TextBox Box(int x,int y,int w,string text,string desc){
            var t=new TextBox{Text=text,Font=normal,BackColor=Color.White,ForeColor=Ink,AccessibleName=desc};
            t.SetBounds(x,y,w,28);sheet.Controls.Add(t);settings.Add(t);return t;
        }
        Button Btn(string text,int x,int y,int w,int h,bool fill,bool setting=true){
            var v=new Button{Text=text,ForeColor=fill?Color.White:Ink,BackColor=fill?Accent:Paper,
                Font=fill?title:strong,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,Cursor=Cursors.Hand};
            v.FlatAppearance.BorderColor=fill?Accent:Color.FromArgb(161,176,169);
            v.FlatAppearance.MouseOverBackColor=fill?Banner.Night:Color.FromArgb(232,234,221);
            v.SetBounds(x,y,w,h);sheet.Controls.Add(v);
            if(setting)settings.Add(v);return v;
        }
        bool PickFolder(TextBox box,string message){
            using(var picker=new FolderBrowserDialog()){
                picker.Description=message;
                if(Directory.Exists(box.Text))picker.SelectedPath=box.Text;
                if(picker.ShowDialog(this)!=DialogResult.OK)return false;
                box.Text=picker.SelectedPath;return true;
            }
        }
        void OpenFolderOrGuide(string path){
            try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
            catch(Exception){Note("경로를 열지 못했습니다. "+path,true);}
        }
        void RefreshStatus(){
            if(status==null||pending!=null)return;
            doneFolder=null;
            long bytes=0;
            foreach(var pair in check){
                if(pair.Value.Checked)bytes+=pair.Key==2?642000000:pair.Key==3?624000000:730100000;
            }
            bool hasText=check.All(p=>!p.Value.Checked||!string.IsNullOrWhiteSpace(dirs[p.Key].Text));
            hook.Enabled=!download.Checked;
            if(download.Checked){hook.Text="설치할 때 공식 배포처에서 받은 파일의 무결성을 확인합니다.";}
            else if(hook.Text=="")hook.Text=lastZip;
            try{
                var f=new FontChoice(false);
                plain.Enabled=f.HasBook;
                if(!f.HasBook&&!plain.Checked)plain.Checked=true;
                fontHint.Text=f.HasBook?(plain.Checked?"본문과 메뉴 모두 맑은 고딕으로 표시합니다.":"본문은 KoPubWorld 바탕, 메뉴는 맑은 고딕으로 표시합니다."):
                    "KoPubWorld 바탕이 없어 기본 글꼴을 사용합니다.";
            }catch(Exception err){Note(err.Message,true);primary.Enabled=false;return;}
            pathNote.Text="만들 폴더  "+Steam.Folder+"     ·     선택 용량  "+(bytes/1e9).ToString("0.00")+" GB";
            primary.Text="한글판 만들기";primary.Enabled=bytes>0&&hasText&&parent.Text.Trim().Length>0;
            progress.Value=0;
            if(bytes==0){Note("원본이 설치된 편을 하나 이상 선택하고 ‘찾기’로 게임 폴더를 알려 주세요.",false);return;}
            if(!hasText){Note("선택한 작품의 실행 파일이 들어 있는 폴더를 지정해 주세요.",false);return;}
            Note("설치 후 새 폴더의 ‘시작’ 파일로 플레이하세요. 저장은 Steam 원본과 별도로 관리됩니다.",false);
        }
        void Note(string text,bool error){status.ForeColor=error?Error:Ink;status.Text=text;}
        void Progress(int n,string text){
            if(IsDisposed||pending==null||pending.IsCancellationRequested)return;
            if(n>=lastPercent){progress.Value=lastPercent=n;Note(n+"%    "+text,false);}
        }
        async void Go(string verifyFolder){
            if(pending!=null)return;
            bool verifying=verifyFolder!=null;
            string success=null,summary=null;
            var taskStop=new CancellationTokenSource();pending=taskStop;
            var options=new Options{Parent=parent.Text.Trim(),Distribution=distribution,
                UseNetwork=download.Checked,OnlySans=plain.Checked,HookFile=download.Checked?"":hook.Text.Trim()};
            foreach(var kv in check)if(kv.Value.Checked)options.Games.Add(kv.Key,dirs[kv.Key].Text.Trim());
            foreach(var v in settings)v.Enabled=false;
            verify.Enabled=false;primary.Enabled=true;primary.Text="중지";AcceptButton=null;lastPercent=0;progress.Value=0;
            try{
                var token=taskStop.Token;
                var ins=new Installer(options,(n,msg)=>BeginInvoke((Action)(()=>{if(pending==taskStop)Progress(n,msg);})),token.ThrowIfCancellationRequested);
                if(verifying){
                    int k=await Task.Run(()=>ins.Verify(verifyFolder));
                    success=verifyFolder;summary="검사 완료   ·   실행 파일과 자료 "+k+"개가 모두 일치합니다.";
                }else{
                    await Task.Run(()=>ins.Install());
                    success=options.Destination;summary="설치 완료   ·   ‘한글판 폴더 열기’를 누르고 원하는 편의 시작 파일을 실행하세요.";
                }
            }catch(OperationCanceledException){Note("중지했습니다. 게임과 저장 파일은 그대로입니다.",false);}
            catch(WebException){Note("후커를 받지 못했습니다. 사용 안내의 주소에서 ZIP을 받아 ‘ZIP 선택’으로 지정해 주세요.",true);}
            catch(UnauthorizedAccessException){Note("쓰기 권한이 있는 다른 폴더를 선택해 주세요.",true);}
            catch(PathTooLongException){Note("경로가 너무 깁니다. 더 짧은 위치를 골라 주세요.",true);}
            catch(Exception e){Note(e.Message,true);}
            finally{
                pending=null;taskStop.Dispose();
                foreach(var v in settings)v.Enabled=true;
                bool ok=success!=null;
                string message=status.Text;bool warning=status.ForeColor==Error;
                RefreshStatus();verify.Enabled=true;AcceptButton=primary;
                if(ok){
                    doneFolder=success;primary.Enabled=true;primary.Text="한글판 폴더 열기";
                    pathNote.Text=success;progress.Value=100;Note(summary,false);
                }else{progress.Value=0;Note(message,warning);}
            }
        }
    }
    internal static class Program {
        [STAThread] public static int Main(){
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try{
                Application.Run(new Wizard(AppDomain.CurrentDomain.BaseDirectory));
                return 0;
            }catch(Exception ex){
                MessageBox.Show(ex.Message,"소서리 한글 패치",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return 1;
            }
        }
    }
}
