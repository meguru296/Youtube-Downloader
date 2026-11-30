using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using System.Net.Http;

[assembly: System.Reflection.AssemblyTitle("视频下载器")]
[assembly: System.Reflection.AssemblyProduct("视频下载器")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]
class VideoDownloader : Form {
    TextBox url = new TextBox(), folder = new TextBox(), log = new TextBox();
    ComboBox quality = new ComboBox();
    Button start, stop, analyze;
    string parsedUrl;
    List<int> heights = new List<int>();
    Label status;
    ProgressBar progress = new ProgressBar();
    Process worker;
    bool cancelled;
    string root = AppDomain.CurrentDomain.BaseDirectory;
    string settings;
    string tools = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bin");
    PictureBox cover = new PictureBox();
    Label videoTitle, videoDetails, coverHint;
    static readonly HttpClient images = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    int previewVersion;

    [STAThread] static void Main() {
        System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new VideoDownloader());
    }
    VideoDownloader() {
        Text = "视频下载器"; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); ClientSize = new Size(760, 770);
        MinimumSize = MaximumSize = Size; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 10);
        BackColor = Color.FromArgb(247,249,252);
        string config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DVDplaylist", "VideoDownloader");
        Directory.CreateDirectory(config); settings = Path.Combine(config, "download-folder.txt");
        Label title = Label("视频下载器",24,20,500,38);
        title.Font = new Font(Font.FontFamily,20,FontStyle.Bold);
        Label("粘贴链接，选择画质，即可保存视频。",26,65,680,25).ForeColor = Color.DimGray;
        Label("视频链接",24,108,180,25);
        url.SetBounds(24,138,462,30); Controls.Add(url);
        Button paste = Button("粘贴链接",498,135,110);
        paste.Click += delegate { try { if(Clipboard.ContainsText()) url.Text=Clipboard.GetText().Trim(); } catch(Exception ex) { Error(ex.Message); } };
        analyze=Button("解析视频",620,135,114);
        analyze.Click += async delegate { await Analyze(); };
        Label("可用画质",24,187,180,25);
        quality.SetBounds(24,216,250,32); quality.DropDownStyle=ComboBoxStyle.DropDownList;
        quality.Items.Add("请先解析视频"); quality.SelectedIndex=0; quality.Enabled=false; Controls.Add(quality);
        Label("解析后显示视频实际提供的清晰度。",290,219,435,30).ForeColor=Color.DimGray;
        Label("保存到",24,267,180,25);
        folder.SetBounds(24,296,588,30); Controls.Add(folder);
        folder.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"yt-dlp");
        try { if(File.Exists(settings)) folder.Text=File.ReadAllText(settings,Encoding.UTF8); } catch {}
        Button browse=Button("选择文件夹",624,293,110);
        browse.Click += delegate { using(var d = new FolderBrowserDialog()) { d.Description="选择视频保存文件夹"; if(Directory.Exists(folder.Text)) d.SelectedPath=folder.Text; if(d.ShowDialog(this)==DialogResult.OK) folder.Text=d.SelectedPath; } };
        start=Button("开始下载",24,348,155); start.BackColor=Color.FromArgb(32,102,229); start.ForeColor=Color.White; start.FlatStyle=FlatStyle.Flat;
        start.Enabled=false;
        stop=Button("停止",191,348,100); stop.Enabled=false;
        Button open=Button("打开文件夹",303,348,130);
        open.Click += delegate { try { Directory.CreateDirectory(folder.Text); Process.Start("explorer.exe",Quote(folder.Text)); } catch(Exception ex) { Error(ex.Message); } };
        status=Label("准备就绪",24,399,710,25);
        progress.SetBounds(24,431,710,10); Controls.Add(progress);
        log.SetBounds(24,458,710,145); log.Multiline=true; log.ScrollBars=ScrollBars.Vertical; log.ReadOnly=true; log.BackColor=Color.White; log.Font=new Font("Microsoft YaHei UI",9); Controls.Add(log);
        foreach(Control c in Controls) if(c.Top>=180) c.Top+=140;
        cover.SetBounds(24,185,208,117); cover.SizeMode=PictureBoxSizeMode.Zoom; cover.BackColor=Color.FromArgb(228,233,241); Controls.Add(cover);
        coverHint=Label("解析后显示视频封面",24,226,208,30); coverHint.TextAlign=ContentAlignment.MiddleCenter; coverHint.BackColor=cover.BackColor; coverHint.BringToFront();
        videoTitle=Label("等待解析视频",250,187,484,65); videoTitle.Font=new Font(Font.FontFamily,12,FontStyle.Bold); videoTitle.AutoEllipsis=true;
        videoDetails=Label("输入链接后点击“解析视频”",250,262,484,40); videoDetails.ForeColor=Color.DimGray;
        start.Click += async delegate { await Download(); };
        url.TextChanged += delegate { parsedUrl=null; quality.Items.Clear(); quality.Items.Add("请先解析视频"); quality.SelectedIndex=0; quality.Enabled=false; start.Enabled=false; ResetPreview(); };
        stop.Click += delegate { Cancel(); };
        FormClosing += delegate(object sender,FormClosingEventArgs e) { if(worker!=null && !worker.HasExited) { if(MessageBox.Show(this,"正在下载，确定停止并退出吗？","退出",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) { e.Cancel=true; return; } Cancel(); } };
    }
    Label Label(string text,int x,int y,int w,int h) { var l=new Label{Text=text}; l.SetBounds(x,y,w,h); Controls.Add(l); return l; }
    Button Button(string text,int x,int y,int w) { var b=new Button{Text=text}; b.SetBounds(x,y,w,38); Controls.Add(b); return b; }
    void Error(string text) { MessageBox.Show(this,text,"提示",MessageBoxButtons.OK,MessageBoxIcon.Information); }
    static string Quote(string value) { return "\"" + Regex.Replace(value, @"(\\*)(""|$)", m => m.Groups[1].Value + m.Groups[1].Value + (m.Groups[2].Value.Length > 0 ? "\\\"" : "")) + "\""; }
    void Append(string line) {
        if(string.IsNullOrEmpty(line)||IsDisposed) return;
        try { BeginInvoke((Action)delegate {
            if(log.TextLength>50000) log.Text=log.Text.Substring(log.TextLength-25000);
            log.AppendText(line+Environment.NewLine);
            Match m=Regex.Match(line,@"\[download\]\s+(\d+(?:\.\d+)?)%");
            double percent;
            if(m.Success && double.TryParse(m.Groups[1].Value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out percent)) {
                progress.Style=ProgressBarStyle.Continuous; progress.Value=Math.Max(0,Math.Min(100,(int)percent)); status.Text="正在下载 · "+percent.ToString("0.0")+"%";
            }
            if(line.Contains("[Merger]")) { status.Text="正在合并视频和声音…"; progress.Style=ProgressBarStyle.Marquee; }
        }); } catch(InvalidOperationException) {}
    }
    void Cancel() {
        cancelled=true;
        try { if(worker!=null && !worker.HasExited) { using(var kill=Process.Start(new ProcessStartInfo("taskkill.exe","/PID "+worker.Id+" /T /F"){UseShellExecute=false,CreateNoWindow=true})) { kill.WaitForExit(3000); } } } catch {}
    }
    string RuntimeArgs() {
        string node=Path.Combine(tools,"node.exe");
        if(!File.Exists(node)) node=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"nodejs\node.exe");
        return File.Exists(node)?" --js-runtimes "+Quote("node:"+node):"";
    }
    void ResetPreview() {
        previewVersion++; var previous=cover.Image; cover.Image=null; if(previous!=null) previous.Dispose();
        coverHint.Text="解析后显示视频封面"; coverHint.Visible=true; videoTitle.Text="等待解析视频"; videoDetails.Text="输入链接后点击“解析视频”";
    }
    public static string ThumbnailUrl(Dictionary<string,object> data) {
        object list, value; string selected=null;
        if(data.TryGetValue("thumbnails",out list) && list is IEnumerable) foreach(object item in (IEnumerable)list) {
            var t=item as Dictionary<string,object>; Uri uri;
            if(t!=null && t.TryGetValue("url",out value) && value!=null && Uri.TryCreate(value.ToString(),UriKind.Absolute,out uri) && (uri.Scheme=="https"||uri.Scheme=="http") && (uri.AbsolutePath.EndsWith(".jpg",StringComparison.OrdinalIgnoreCase)||uri.AbsolutePath.EndsWith(".png",StringComparison.OrdinalIgnoreCase))) selected=uri.AbsoluteUri;
        }
        if(selected==null && data.TryGetValue("thumbnail",out value) && value!=null) {
            Uri uri; if(Uri.TryCreate(value.ToString(),UriKind.Absolute,out uri) && (uri.Scheme=="https"||uri.Scheme=="http")) selected=uri.AbsoluteUri;
        }
        return selected;
    }
    async Task ShowPreview(Dictionary<string,object> data) {
        int version=++previewVersion;
        object value; videoTitle.Text=data.TryGetValue("title",out value)?Convert.ToString(value):"视频";
        string creator=data.TryGetValue("uploader",out value)?Convert.ToString(value):"";
        double seconds=0; if(data.TryGetValue("duration",out value)&&value!=null) seconds=Convert.ToDouble(value);
        videoDetails.Text=creator+(seconds>0?"  ·  "+TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss"):"");
        string address=ThumbnailUrl(data);
        if(address==null) { coverHint.Text="此视频未提供封面"; return; }
        coverHint.Text="正在加载封面…";
        try {
            byte[] bytes=await images.GetByteArrayAsync(address);
            using(var stream=new MemoryStream(bytes)) using(var img=Image.FromStream(stream)) {
                if(IsDisposed||version!=previewVersion) return;
                var old=cover.Image; cover.Image=new Bitmap(img); if(old!=null) old.Dispose(); coverHint.Visible=false;
            }
        } catch(Exception) { if(!IsDisposed&&version==previewVersion) { coverHint.Text="封面加载失败"; coverHint.Visible=true; } }
    }
    public static List<int> ReadHeights(Dictionary<string,object> data) {
        var available=new SortedSet<int>(); object formats;
        if(data.TryGetValue("formats",out formats)) foreach(var item in (IEnumerable)formats) {
            var f=item as Dictionary<string,object>; object v,h,drm;
            if(f!=null && f.TryGetValue("vcodec",out v) && v!=null && v.ToString()!="none" && f.TryGetValue("height",out h) && h!=null && !(f.TryGetValue("has_drm",out drm)&&drm is bool&&(bool)drm)) {
                int resolution=Convert.ToInt32(h); if(resolution>0) available.Add(resolution);
            }
        }
        return available.Reverse().ToList();
    }
    async Task Analyze() {
        Uri uri; string link=url.Text.Trim();
        if(!Uri.TryCreate(link,UriKind.Absolute,out uri)||(uri.Scheme!="https"&&uri.Scheme!="http")) { Error("请先粘贴有效的视频链接。"); return; }
        if(worker!=null) return;
        analyze.Enabled=false; start.Enabled=false; stop.Enabled=true; quality.Enabled=false; url.Enabled=false; cancelled=false;
        parsedUrl=null; ResetPreview(); coverHint.Text="正在解析…"; log.Clear(); status.Text="正在解析视频和可用画质…"; progress.Style=ProgressBarStyle.Marquee;
        try {
            string args="--ignore-config --encoding utf-8 --no-playlist --skip-download --dump-single-json"+RuntimeArgs()+" -- "+Quote(link);
            worker=new Process{StartInfo=new ProcessStartInfo(Path.Combine(tools,"yt-dlp.exe"),args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=root}};
            worker.ErrorDataReceived+=(s,e)=>Append(e.Data);
            worker.Start(); worker.BeginErrorReadLine();
            Task<string> output=worker.StandardOutput.ReadToEndAsync();
            await Task.Run(()=>worker.WaitForExit()); string json=await output;
            if(cancelled) { status.Text="已取消解析"; return; }
            if(worker.ExitCode!=0) { status.Text="解析失败 · 请查看下方信息"; return; }
            var serializer=new JavaScriptSerializer{MaxJsonLength=int.MaxValue};
            var data=serializer.Deserialize<Dictionary<string,object>>(json);
            heights=ReadHeights(data);
            if(heights.Count==0) { status.Text="未找到可下载的视频画质"; return; }
            quality.Items.Clear();
            foreach(int height in heights) quality.Items.Add(height+"p"+(height==heights[0]?" · 最高画质":""));
            quality.SelectedIndex=0; quality.Enabled=true; parsedUrl=link;
            object title; string name=data.TryGetValue("title",out title)?Convert.ToString(title):"视频";
            status.Text="解析完成 · "+name; log.AppendText("视频："+name+Environment.NewLine+"可用画质："+string.Join("、",heights.Select(h=>h+"p"))+Environment.NewLine);
            await ShowPreview(data);
        } catch(Exception ex) { status.Text="解析失败"; Append(ex.Message); }
        finally { if(worker!=null) { worker.Dispose(); worker=null; } if(parsedUrl==null) coverHint.Text="尚未获取到封面"; progress.Style=ProgressBarStyle.Continuous; progress.Value=0; analyze.Enabled=true; url.Enabled=true; stop.Enabled=false; start.Enabled=parsedUrl==url.Text.Trim()&&quality.Enabled; }
    }
    async Task Download() {
        Uri uri; string link=url.Text.Trim();
        if(!Uri.TryCreate(link,UriKind.Absolute,out uri)||(uri.Scheme!="https"&&uri.Scheme!="http")) { Error("请先粘贴有效的视频链接。"); return; }
        if(parsedUrl!=link||!quality.Enabled) { Error("请先解析当前视频。"); return; }
        string yt=Path.Combine(tools,"yt-dlp.exe");
        if(!File.Exists(yt)||!File.Exists(Path.Combine(tools,"ffmpeg.exe"))) { Error("缺少下载组件，请重新完整解压软件包，保留 bin 文件夹。"); return; }
        try { folder.Text=Path.GetFullPath(folder.Text.Trim()); Directory.CreateDirectory(folder.Text); } catch(Exception ex) { Error("保存位置无效："+ex.Message); return; }
        try { File.WriteAllText(settings,folder.Text,Encoding.UTF8); } catch {}
        int h=heights[quality.SelectedIndex];
        string fmt="bv*[height="+h+"]+ba/b[height="+h+"]";
        string args="--ignore-config --newline --encoding utf-8 --no-playlist --windows-filenames --merge-output-format mp4 --ffmpeg-location "+Quote(tools)+" -f "+Quote(fmt)+" -P "+Quote(folder.Text);
        args+=RuntimeArgs();
        args+=" -- "+Quote(link);
        log.Clear(); progress.Value=0; progress.Style=ProgressBarStyle.Marquee; status.Text="正在连接并读取视频信息…"; start.Enabled=false; stop.Enabled=true; analyze.Enabled=false; url.Enabled=false; quality.Enabled=false; cancelled=false;
        try {
            var info=new ProcessStartInfo(yt,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=root};
            worker=new Process{StartInfo=info}; worker.OutputDataReceived+=(s,e)=>Append(e.Data); worker.ErrorDataReceived+=(s,e)=>Append(e.Data);
            worker.Start(); worker.BeginOutputReadLine(); worker.BeginErrorReadLine();
            await Task.Run(()=>worker.WaitForExit());
            int code=worker.ExitCode;
            progress.Style=ProgressBarStyle.Continuous;
            if(cancelled) { status.Text="已停止，可重新开始以继续下载"; }
            else if(code==0) { progress.Value=100; status.Text="下载完成 · 点击“打开文件夹”查看视频"; }
            else { status.Text="下载未完成 · 请查看下方信息"; }
        } catch(Exception ex) { status.Text="无法开始下载"; Append(ex.Message); }
        finally { if(worker!=null) { worker.Dispose(); worker=null; } start.Enabled=parsedUrl==url.Text.Trim(); stop.Enabled=false; analyze.Enabled=true; url.Enabled=true; quality.Enabled=true; }
    }
}


