// Installer and update notifier for the Arabic fan translation of Limbus Company.
// It only talks to this project's GitHub Releases page, only writes the translation folder
// (Lang\ar) and the "lang" setting, and never runs anything it downloads.
// Build: build.bat (uses the C# compiler that comes with Windows).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Limbus Company Arabic Translation")]
[assembly: AssemblyDescription("Unofficial fan translation: installer and update notifier")]
[assembly: AssemblyProduct("Limbus Arabic")]
[assembly: AssemblyVersion("1.0.0.0")]

static partial class Config
{
    // Repo is in Repo.cs, written by make_release.py
    public const string Zip = "Limbus-Arabic.zip", GameId = "1973530";
#if TEST
    public const int Stall = 4;
    public static string Api = Environment.GetEnvironmentVariable("LA_API");
    public static string Home = Environment.GetEnvironmentVariable("LA_HOME");
#else
    public const int Stall = 30;
    public static string Api = "https://api.github.com/repos/" + Repo + "/releases/latest";
    public static string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LimbusArabic");
#endif
}

class Release { public Version Version; public string Tag, Notes, Url, Sha; }

static class Core
{
    public static string Game;                                   // the Limbus Company folder

    static string Lang { get { return Path.Combine(Game, "LimbusCompany_Data", "Lang"); } }
    static string Ar { get { return Path.Combine(Lang, "ar"); } }
    static bool IsGame(string d) { return !string.IsNullOrEmpty(d) && Directory.Exists(Path.Combine(d, "LimbusCompany_Data")); }

    public static bool FindGame()
    {
        string saved = Path.Combine(Config.Home, "game.txt");
        if (File.Exists(saved) && IsGame(Game = File.ReadAllText(saved).Trim())) return true;
        Game = null;
#if TEST
        return false;
#else
        var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (steam == null) return false;
        var libs = new List<string> { steam };
        string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (File.Exists(vdf))
            foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")) libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
        foreach (var l in libs)
        {
            string d = Path.GetFullPath(Path.Combine(l, "steamapps", "common", "Limbus Company"));
            if (IsGame(d)) { Game = d; return true; }
        }
        return false;
#endif
    }

    public static bool SetGame(string d)
    {
        if (!IsGame(d)) return false;
        Game = d; Directory.CreateDirectory(Config.Home); File.WriteAllText(Path.Combine(Config.Home, "game.txt"), d);
        return true;
    }

    /// <summary>null: not installed. 0.0: there is an "ar" folder, but not one that this app installed.</summary>
    public static Version Installed()
    {
        if (Game == null || !Directory.Exists(Ar)) return null;
        string f = Path.Combine(Ar, "version.txt"); Version v;
        return File.Exists(f) && Version.TryParse(File.ReadAllText(f).Trim(), out v) ? v : new Version(0, 0);
    }

    static string SeenFile { get { return Path.Combine(Config.Home, "seen.txt"); } }
    /// <summary>The popup comes once for each release: not again after the player has closed it.</summary>
    public static bool Seen(Release r) { try { return File.ReadAllText(SeenFile).Trim() == r.Version.ToString(); } catch (Exception) { return false; } }
    public static void SetSeen(Release r) { try { Directory.CreateDirectory(Config.Home); File.WriteAllText(SeenFile, r.Version.ToString()); } catch (Exception) { } }

    public static bool GameRunning() { 
#if TEST
        return Environment.GetEnvironmentVariable("LA_RUNNING") == "1";
#else
        return Process.GetProcessesByName("LimbusCompany").Length > 0;
#endif
     }

    static WebClient Web()
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var w = new Client { Encoding = Encoding.UTF8 };
        w.Headers[HttpRequestHeader.UserAgent] = "LimbusArabic";
        return w;
    }

    class Client : WebClient
    {
        protected override WebRequest GetWebRequest(Uri u) { var r = base.GetWebRequest(u); r.Timeout = 6000; return r; }
    }

    public static Release Latest()
    {
        var d = new JavaScriptSerializer { MaxJsonLength = 10000000 }.Deserialize<Dictionary<string, object>>(Web().DownloadString(Config.Api));
        var r = new Release { Tag = (string)d["tag_name"], Notes = ((d.ContainsKey("body") ? d["body"] as string : null) ?? "").Replace("\r", "").Trim() };
        if (!Version.TryParse(r.Tag.TrimStart('v', 'V'), out r.Version)) throw new InvalidDataException("version");
        foreach (Dictionary<string, object> a in (System.Collections.IEnumerable)d["assets"])
            if ((string)a["name"] == Config.Zip)
            {
                r.Url = (string)a["browser_download_url"];
                r.Sha = a.ContainsKey("digest") ? a["digest"] as string : null;
            }
        if (r.Url == null) throw new InvalidDataException("no download");
#if !TEST
        if (!r.Url.StartsWith("https://github.com/" + Config.Repo + "/", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("address");
#endif
        return r;
    }

    public static async Task Install(Release r, Action<int> progress)
    {
        if (GameRunning()) throw new GameOpenException();
        string tmp = Path.Combine(Game, "LimbusArabic_tmp"), zip = Path.Combine(tmp, "download.zip"), fresh = Path.Combine(tmp, "ar");
        if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        Directory.CreateDirectory(tmp);
        try
        {
            using (var w = Web())
            {
                var last = DateTime.UtcNow;
                w.DownloadProgressChanged += (s, e) => { last = DateTime.UtcNow; progress(e.ProgressPercentage * 8 / 10); };
                var job = w.DownloadFileTaskAsync(new Uri(r.Url), zip);
                while (await Task.WhenAny(job, Task.Delay(1000)) != job)
                    if ((DateTime.UtcNow - last).TotalSeconds > Config.Stall) w.CancelAsync();      // the connection hangs
                await job;
            }
            await Task.Run(() =>
            {
                using (var sha = SHA256.Create()) using (var f = File.OpenRead(zip))
                {
                    string h = "sha256:" + BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
                    if (r.Sha != null && r.Sha != h) throw new InvalidDataException("checksum");
                }
                Unpack(zip, fresh, p => progress(80 + p / 5));
                File.WriteAllText(Path.Combine(fresh, "version.txt"), r.Version.ToString());      // the release decides the number, or a wrong one in the zip would bring the popup back every time
                Swap(fresh);
            });
            progress(100);
        }
        finally { try { Directory.Delete(tmp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    static void Unpack(string zip, string to, Action<int> progress)
    {
        string root = Path.GetFullPath(to) + Path.DirectorySeparatorChar; int n = 0;
        using (var z = ZipFile.OpenRead(zip))
        {
            foreach (var e in z.Entries)
            {
                n++;
                string name = e.FullName.Replace('\\', '/');
                if (!name.StartsWith("ar/") || name.EndsWith("/")) continue;
                string ext = Path.GetExtension(name).ToLowerInvariant();
                if (ext != ".json" && ext != ".ttf" && ext != ".txt") throw new InvalidDataException(name);
                string p = Path.GetFullPath(Path.Combine(root, name.Substring(3)));
                if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(name);
                Directory.CreateDirectory(Path.GetDirectoryName(p));
                e.ExtractToFile(p, true);
                if (n % 50 == 0) progress(n * 100 / z.Entries.Count);
            }
        }
        if (!File.Exists(Path.Combine(to, "version.txt")) || !Directory.Exists(Path.Combine(to, "StoryData"))) throw new InvalidDataException("incomplete");
    }

    /// <summary>Moves a folder. Windows refuses while any program, such as a virus scanner, still has one of the new files open: wait and try again.</summary>
    static void Move(string from, string to)
    {
        for (int i = 0; ; i++)
        {
            try { Directory.Move(from, to); return; }
            catch (IOException) { if (i == 40 || Directory.Exists(to) || !Directory.Exists(from)) throw; }
            catch (UnauthorizedAccessException) { if (i == 40) throw; }
            System.Threading.Thread.Sleep(250);
        }
    }

    /// <summary>The old folder is kept as "LimbusArabic_previous" in the game folder, and put back if anything fails.</summary>
    static void Swap(string fresh)
    {
        string old = Path.Combine(Game, "LimbusArabic_previous"); bool had = Directory.Exists(Ar), first = Installed() == null;
        Directory.CreateDirectory(Lang);
        if (had)
        {
            if (Directory.Exists(old))
            {
                // never throw away a folder that this app did not install itself
                if (File.Exists(Path.Combine(old, "version.txt"))) Directory.Delete(old, true);
                else Move(old, old + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            }
            Move(Ar, old);
        }
        try { Move(fresh, Ar); }
        catch { if (had && !Directory.Exists(Ar)) Move(old, Ar); throw; }
        if (first) SetLanguage("ar");
    }

    static void SetLanguage(string l)
    {
        string f = Path.Combine(Lang, "config.json");
        if (!File.Exists(f))
        {
            if (l != "") File.WriteAllText(f, "{\r\n    \"lang\": \"" + l + "\",\r\n    \"titleFont\": \"\",\r\n    \"contextFont\": \"\",\r\n    \"samplingPointSize\": 78,\r\n    \"padding\": 5\r\n}");
            return;
        }
        File.WriteAllText(f, Regex.Replace(File.ReadAllText(f), "(\"lang\"\\s*:\\s*\")[^\"]*(\")", "${1}" + l + "${2}"));
    }

    public static void Remove()
    {
        if (GameRunning()) throw new GameOpenException();
        string f = Path.Combine(Lang, "config.json");
        bool ours = File.Exists(Path.Combine(Ar, "version.txt"));
        if (ours) Directory.Delete(Ar, true);
        else Move(Ar, Path.Combine(Game, "LimbusArabic_previous_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")));
        if (File.Exists(f) && Regex.IsMatch(File.ReadAllText(f), "\"lang\"\\s*:\\s*\"ar\"")) SetLanguage("");
    }

    /// <summary>Copies the app to a fixed place and puts a shortcut on the desktop that checks for updates and starts the game.</summary>
    public static string Settle()
    {
        Directory.CreateDirectory(Config.Home);
        string me = Application.ExecutablePath, home = Path.Combine(Config.Home, "LimbusArabic.exe");
        if (!string.Equals(Path.GetFullPath(me), Path.GetFullPath(home), StringComparison.OrdinalIgnoreCase)) File.Copy(me, home, true);
#if !TEST
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic s = shell.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Limbus Company Arabic.lnk"));
        s.TargetPath = home; s.Arguments = "--play"; s.IconLocation = Path.Combine(Game, "LimbusCompany.exe") + ",0"; s.Save();
#endif
        return home;
    }

    public static void Play()
    {
#if TEST
        Console.WriteLine("PLAY");
#else
        Process.Start("steam://rungameid/" + Config.GameId);
#endif
    }
}

class GameOpenException : Exception { }

/// <summary>Button with cut corners: blood red for the main action, gold outline for the other one.</summary>
class Pill : Button
{
    readonly bool strong; bool over, down;
    public Pill(bool strong)
    {
        this.strong = strong; Cursor = Cursors.Hand; Font = new Font("Segoe UI", 12f, strong ? FontStyle.Bold : FontStyle.Regular);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Ui.Behind(g, this); g.SmoothingMode = SmoothingMode.AntiAlias; float c = Height / 4f;
        Color back = strong ? (!Enabled ? Ui.RedSoft : down ? Ui.RedDark : over ? Ui.RedHover : Ui.Red) : over && Enabled ? Ui.Raised : Ui.Panel, text = strong ? Ui.Bone : Ui.Gold;
        using (var p = Ui.Cut(new RectangleF(1, 1, Width - 3, Height - 3), c)) { using (var b = new SolidBrush(back)) g.FillPath(b, p); using (var n = new Pen(strong ? Ui.Gold : Ui.GoldDim, 1.5f)) g.DrawPath(n, p); }
        if (Focused && ShowFocusCues) using (var p = Ui.Cut(new RectangleF(5, 5, Width - 11, Height - 11), c - 2)) using (var n = new Pen(text, 1f) { DashStyle = DashStyle.Dot }) g.DrawPath(n, p);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.SingleLine);
    }
}

/// <summary>Dark plate with cut corners and a thin gold border; also draws the progress bar.</summary>
class Card : System.Windows.Forms.Panel
{
    public int Percent = -1;
    public Card() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Ui.Behind(g, this); g.SmoothingMode = SmoothingMode.AntiAlias; float c = Percent >= 0 ? Height / 2f : 12;
        using (var p = Ui.Cut(new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), c)) { using (var b = new SolidBrush(Ui.Panel)) g.FillPath(b, p); using (var n = new Pen(Ui.GoldDim)) g.DrawPath(n, p); }
        float w = Math.Max(Height, (Width - 2) * Percent / 100f);
        if (Percent > 0) using (var p = Ui.Cut(new RectangleF(Width - 1.5f - w, 0.5f, w, Height - 2), c)) using (var b = new SolidBrush(Ui.RedHover)) g.FillPath(b, p);      // fills from the right, as Arabic reads
    }
}

class Ui : Form
{
    public static readonly Color Back = Color.FromArgb(17, 14, 15), Panel = Color.FromArgb(24, 19, 20), Raised = Color.FromArgb(52, 38, 32), Bone = Color.FromArgb(242, 230, 208), Dim = Color.FromArgb(190, 174, 152),
        Gold = Color.FromArgb(222, 184, 116), GoldDim = Color.FromArgb(112, 82, 44), Red = Color.FromArgb(150, 24, 30), RedHover = Color.FromArgb(186, 36, 38), RedDark = Color.FromArgb(116, 16, 22), RedSoft = Color.FromArgb(86, 30, 32), Warn = Color.FromArgb(244, 130, 112);

    readonly bool notifyOnly; readonly Action afterwards; Release latest; bool busy, tried;
    readonly Label title, status; readonly TextBox notes; readonly Pill main, second; readonly Card bar, box; readonly FlowLayoutPanel links;

    public static GraphicsPath Cut(RectangleF r, float c)
    {
        var p = new GraphicsPath(); p.AddPolygon(new[] { new PointF(r.X + c, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right, r.Bottom - c), new PointF(r.Right - c, r.Bottom), new PointF(r.X, r.Bottom), new PointF(r.X, r.Y + c) }); return p;
    }
    /// <summary>The piece of the window picture that lies behind a control.</summary>
    public static void Behind(Graphics g, Control c)
    {
        var f = c.Parent; g.Clear(Back); if (f != null && f.BackgroundImage != null) g.DrawImage(f.BackgroundImage, new Rectangle(-c.Left, -c.Top, f.ClientSize.Width, f.ClientSize.Height));
    }
    static Image Picture(string name) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (var b = new Bitmap(s)) return new Bitmap(b); }

    public Ui(bool notifyOnly, Release known, Action afterwards)
    {
        this.notifyOnly = notifyOnly; this.afterwards = afterwards; latest = known;
        Text = "الترجمة العربية لـ Limbus Company"; AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(500, 430); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        RightToLeft = RightToLeft.Yes; BackColor = Back; ForeColor = Bone; BackgroundImageLayout = ImageLayout.Stretch; DoubleBuffered = true; Font = new Font("Segoe UI", 10.5f);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { }
        var logo = new PictureBox { Bounds = new Rectangle(412, 20, 56, 56), SizeMode = PictureBoxSizeMode.Zoom, TabStop = false, BackColor = Color.Transparent, Image = Picture("logo.png") };
        title = new Label { Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = Gold, BackColor = Color.Transparent, Bounds = new Rectangle(28, 22, 376, 52), TextAlign = ContentAlignment.MiddleLeft };
        status = new Label { Font = new Font("Segoe UI", 11f), ForeColor = Dim, BackColor = Color.Transparent, Bounds = new Rectangle(31, 98, 438, 46), TextAlign = ContentAlignment.TopLeft };
        notes = new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Panel, ForeColor = Bone, Dock = DockStyle.Fill, TabStop = false };
        box = new Card { Bounds = new Rectangle(32, 150, 436, 152), Padding = new Padding(16, 12, 16, 12) }; box.Controls.Add(notes);
        notes.HandleCreated += (s, e) => { try { SetWindowTheme(notes.Handle, "DarkMode_Explorer", null); } catch (Exception) { } };      // dark scroll bar for long notes
        bar = new Card { Percent = 0, Bounds = new Rectangle(32, 314, 436, 10), Visible = false };
        main = new Pill(true) { Bounds = new Rectangle(184, 334, 284, 48) }; second = new Pill(false) { Bounds = new Rectangle(32, 334, 140, 48) };
        links = new FlowLayoutPanel { Bounds = new Rectangle(28, 394, 444, 28), WrapContents = false, BackColor = Color.Transparent };
        if (!notifyOnly) { Link("التنبيه عند التشغيل من Steam", (s, e) => SteamHelp()); Link("صفحة المشروع", (s, e) => Process.Start("https://github.com/" + Config.Repo)); Link("إزالة الترجمة", (s, e) => Uninstall()); }
        else links.Controls.Add(new Label { Text = "يظهر هذا التنبيه مرة واحدة لكل إصدار. للتحديث لاحقا افتح LimbusArabic.exe", AutoSize = true, ForeColor = Dim, Margin = new Padding(4, 2, 4, 0), Font = new Font("Segoe UI", 9.5f) });
        Controls.AddRange(new Control[] { logo, title, status, box, bar, main, second, links });
        main.Click += (s, e) => MainClick(); second.Click += (s, e) => SecondClick();
        if (known != null) Shown += (s, e) => main.Focus(); else Shown += async (s, e) => await Look();
        FormClosing += (s, e) => { if (busy) e.Cancel = true; else if (notifyOnly && !tried) Core.SetSeen(latest); };      // an update that failed is offered again
        if (known != null) Refresh2(null); else Say("الترجمة العربية", "جارٍ البحث عن آخر إصدار...", "", null, null);
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr w, int what, ref int value, int size);
    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr w, string app, string ids);
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e); using (var b = Picture("back.png")) BackgroundImage = new Bitmap(b, ClientSize);      // scaled once, after the window has its final size
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e); int on = 1, paper = ColorTranslator.ToWin32(Back), ink = ColorTranslator.ToWin32(Gold);
        try { DwmSetWindowAttribute(Handle, 20, ref on, 4); DwmSetWindowAttribute(Handle, 35, ref paper, 4); DwmSetWindowAttribute(Handle, 36, ref ink, 4); } catch (Exception) { }      // title bar in the window's colours, where Windows has it
    }

    void Link(string t, EventHandler go)
    {
        var l = new LinkLabel { Text = t, AutoSize = true, LinkColor = Dim, ActiveLinkColor = Gold, LinkBehavior = LinkBehavior.HoverUnderline, Margin = new Padding(4, 2, 18, 0), Font = new Font("Segoe UI", 9.5f) };
        l.LinkClicked += (s, e) => { if (!busy) go(s, e); }; links.Controls.Add(l);
    }

    void Say(string t, string s, string n, string a, string b)
    {
        title.Text = t; status.Text = s; notes.Text = (n ?? "").Replace("\n", "\r\n"); box.Visible = !string.IsNullOrEmpty(n);
        bool tall = TextRenderer.MeasureText(notes.Text, notes.Font, new Size(notes.Width - 24, 0), TextFormatFlags.WordBreak).Height > notes.Height;
        notes.ScrollBars = tall ? ScrollBars.Vertical : ScrollBars.None;
        main.Visible = a != null; main.Text = a ?? ""; second.Visible = b != null; second.Text = b ?? ""; if (main.Visible) main.Focus();
    }

    async Task Look()
    {
        if (!Core.FindGame()) { Say("أين اللعبة؟", "لم أجد مجلد Limbus Company. اختره بنفسك، ثم أكمل التثبيت.", "", "اختر مجلد اللعبة", null); return; }
        string error = null;
        try { latest = await Task.Run(() => Core.Latest()); } catch (Exception) { error = "تعذر الاتصال بصفحة التحديثات. تحقق من الإنترنت ثم حاول مجددا."; }
        Refresh2(error);
    }

    static string Show(Version v) { return "\u200E" + v.ToString() + "\u200E"; }
    static string Clean(string md) { return Regex.Replace(Regex.Replace(md, @"(?m)^#+\s*", ""), @"(?m)^[-*]\s+", "• ").Replace("**", ""); }

    void Refresh2(string error)
    {
        var have = Core.Installed();
        if (latest == null) Say("الترجمة العربية", error, "", "حاول مجددا", have != null ? "ابدأ اللعبة" : null);
        else if (have == null) Say("تثبيت الترجمة العربية", "الإصدار " + Show(latest.Version) + " جاهز للتثبيت. ترجمة مجانية غير رسمية من المعجبين.", Clean(latest.Notes), "ثبّت الترجمة", null);
        else if (have < latest.Version) Say("يتوفر تحديث جديد", have.Major == 0 && have.Minor == 0 ? "الإصدار الجديد " + Show(latest.Version) + ". ستبقى نسختك الحالية محفوظة في مجلد اللعبة." : "إصدارك الحالي " + Show(have) + "، والإصدار الجديد " + Show(latest.Version) + ".", Clean(latest.Notes), "حدّث الآن", notifyOnly ? "ليس الآن" : "ابدأ اللعبة");
        else Say("الترجمة محدَّثة", "لديك آخر إصدار: " + Show(have) + ".", Clean(latest.Notes), "ابدأ اللعبة", null);
    }

    async void MainClick()
    {
        if (busy) return;
        if (Core.Game == null)
        {
            using (var d = new FolderBrowserDialog { Description = "اختر مجلد Limbus Company" })
                if (d.ShowDialog(this) == DialogResult.OK && !Core.SetGame(d.SelectedPath)) MessageBox.Show(this, "هذا ليس مجلد اللعبة. يجب أن يكون بداخله مجلد LimbusCompany_Data.", Text);
            await Look(); return;
        }
        if (latest == null) { await Look(); return; }
        var have = Core.Installed();
        if (have != null && have >= latest.Version) { Core.Play(); Close(); return; }
        busy = tried = true; main.Enabled = second.Enabled = false; bar.Visible = true; string text = main.Text; main.Text = "جارٍ التنزيل...";
        string error = null;
        try
        {
            int shown = -1;
            // away from the window's thread, so a busy window can never look like a hanging download
            await Task.Run(() => Core.Install(latest, p => { if (p == shown || !IsHandleCreated) return; shown = p; BeginInvoke((Action)(() => { bar.Percent = p; bar.Invalidate(); if (busy) main.Text = "جارٍ التنزيل... " + "\u200E" + p + "%\u200E"; })); }));
            try { Core.Settle(); } catch (Exception) { }          // the translation works without the shortcut
        }
        catch (GameOpenException) { error = "أغلق اللعبة أولا، ثم حاول مجددا."; }
        catch (UnauthorizedAccessException) { error = "لا يسمح Windows بالكتابة في مجلد اللعبة. أغلق اللعبة وأي مجلد مفتوح منها ثم حاول مجددا."; }
        catch (InvalidDataException) { error = "الملف الذي نُزّل غير سليم، فلم يتغير شيء. حاول مجددا بعد قليل."; }
        catch (Exception x)
        {
#if TEST
            Console.WriteLine("[" + x + "]");
#endif
            error = x is IOException ? "لم يكتمل التثبيت، فلم يتغير شيء. أغلق أي برنامج يستخدم مجلد اللعبة ثم حاول مجددا." : "لم يكتمل التنزيل، فلم يتغير شيء. تحقق من الإنترنت ثم حاول مجددا.";
        }
        busy = false; main.Enabled = second.Enabled = true; bar.Visible = false; bar.Percent = 0;
        if (error != null) { main.Text = text; status.Text = error; status.ForeColor = Warn; return; }
        status.ForeColor = Dim;
        if (notifyOnly) { Close(); return; }
        Refresh2(null);
        status.Text = "تم. لديك الآن الإصدار " + Show(latest.Version) + ". افتح اللعبة من الاختصار الجديد على سطح المكتب لتصلك التحديثات.";
    }

    void SecondClick() { if (busy) return; if (!notifyOnly) Core.Play(); Close(); }

    void SteamHelp()
    {
        string line;
        try { line = "\"" + Core.Settle() + "\" --steam %command%"; Clipboard.SetText(line); } catch (Exception) { return; }
        MessageBox.Show(this, "نُسخ السطر المطلوب.\n\n1. في Steam انقر بزر الفأرة الأيمن على Limbus Company ثم Properties.\n2. الصق السطر في خانة Launch Options.\n\nبعدها يظهر التنبيه قبل بدء اللعبة من Steam، وفقط حين يصدر تحديث جديد.", Text, MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
    }

    void Uninstall()
    {
        if (Core.Installed() == null) return;
        if (MessageBox.Show(this, "هل تريد إزالة الترجمة العربية من اللعبة؟", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign) != DialogResult.Yes) return;
        try { Core.Remove(); Refresh2(null); }
        catch (GameOpenException) { status.Text = "أغلق اللعبة أولا، ثم حاول مجددا."; }
        catch (Exception) { status.Text = "تعذرت الإزالة. أغلق اللعبة وأي مجلد مفتوح منها ثم حاول مجددا."; }
    }

#if TEST
    public void Snap(string file) { using (var b = new Bitmap(Width, Height)) { DrawToBitmap(b, new Rectangle(0, 0, Width, Height)); b.Save(file); } }
    public void Press() { MainClick(); }
    public void Later() { SecondClick(); }
    public bool Busy { get { return busy; } }
    public string State { get { return title.Text + " | " + status.Text + " | " + main.Text + " | " + second.Text; } }
#endif
}

static class Program
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    /// <summary>Before the game starts: shows the popup only when a new release is out, once for each release. Never keeps anyone from playing.</summary>
    static void Notify()
    {
        try
        {
            if (!Core.FindGame()) return;
            var have = Core.Installed(); if (have == null) return;
            var r = Core.Latest();
            if (have >= r.Version || Core.Seen(r)) return;
            var ui = new Ui(true, r, null);
#if TEST
            Test.Auto(ui);
#endif
            Application.Run(ui);
        }
        catch (Exception) { }
    }

    [STAThread]
    static void Main(string[] args)
    {
        SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
#if TEST
        if (args.Length > 0 && args[0] == "--test") { Test.Run(args); return; }
#endif
        string mode = args.Length > 0 ? args[0] : "";
        if (mode == "--steam")                                   // Steam launch options: "...LimbusArabic.exe" --steam %command%
        {
            Notify();
            if (args.Length > 1)
            {
                string rest = string.Join(" ", args.Skip(2).Select(a => a.Contains(" ") ? "\"" + a + "\"" : a));
                Process.Start(new ProcessStartInfo(args[1], rest) { WorkingDirectory = Path.GetDirectoryName(args[1]), UseShellExecute = false });
            }
        }
        else if (mode == "--play") { Notify(); Core.Play(); }
        else Application.Run(new Ui(false, null, null));
    }
}
