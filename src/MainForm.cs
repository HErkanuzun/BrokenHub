using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BrokenHub
{
    class MainForm : Form, ISurface
    {
        readonly TitleBar titleBar = new TitleBar();
        readonly AppHeader header = new AppHeader();
        protected override void WndProc(ref Message m)
        {
            // Sürücü takıldı / çıkarıldı: Windows bunu yalnızca en dıştaki pencereye söyler, içerideki araçlara Hub iletir
            if (m.Msg == 0x219) foreach (var p in pages) p.Activated();
            if (!Frame.Handle(this, ref m, titleBar.Height + header.Height)) base.WndProc(ref m);
        }
        protected override void SetBoundsCore(int x, int y, int w, int h, BoundsSpecified s) { base.SetBoundsCore(x, y, w, Frame.FixHeight(this, w, h), s); }
        public void PaintSurface(Graphics g, Rectangle r) { Glass.Backdrop(g, ClientSize, Point.Empty, r); }
        protected override void OnPaintBackground(PaintEventArgs e) { PaintSurface(e.Graphics, e.ClipRectangle); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(true); }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); titleBar.Invalidate(); }
        readonly Settings cfg;
        readonly BufferedPanel page = new BufferedPanel();
        readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
        public bool ExitRequested;

        readonly List<Tool> tools = Catalog.All();
        readonly Tool self = Catalog.Self();
        readonly SideBar side = new SideBar();
        readonly List<Page> pages = new List<Page>();      // Hub'ın içinde açık araçlar
        Page current;                                      // null: ana sayfa
        Tool pending;                                      // sürüm bilgisi gelince açılacak
        readonly List<ToolCard> cards = new List<ToolCard>();
        volatile bool refreshing;
        DateTime lastRefresh = DateTime.MinValue;

        PictureBox logo;
        Label lblTitle, lblSub, secTools, lblFoot;
        Seg segLang;
        FlatButton btnAbout, btnRefresh, btnUpdateAll;
        Toggle tglPreviews;
        StatusBox info;

        public MainForm(Settings cfg)
        {
            this.cfg = cfg;
            Text = AppInfo.Name + " " + AppInfo.Version;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            AutoScaleMode = AutoScaleMode.None;
            Icon = Theme.AppIcon(32);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            using (var g = CreateGraphics()) Theme.S = Math.Max(1f, g.DpiX / 96f);

            page.Dock = DockStyle.Fill;
            page.BackColor = Theme.Bg;
            page.AutoScroll = true;
            page.Resize += delegate { DoLayout(); };
            Controls.Add(page);
            BrokenUi.GlassScroll.Attach(page, Theme.Bg, Theme.Accent);   // beyaz Windows çubuğu yerine koyu cam çubuk
            BrokenUi.GlassScroll.Under = Glass.PaintUnder;
            header.Dock = DockStyle.Top;
            Controls.Add(header);
            side.Dock = DockStyle.Left;
            side.Width = SideBar.Wide;
            side.Picked += delegate (Tool t) { if (t == null) ShowPage(null); else OpenTool(t); };
            side.Menu += SideMenu;
            Controls.Add(side);
            titleBar.ShowTitle = false;
            titleBar.Dock = DockStyle.Top;
            Controls.Add(titleBar);

            BuildUi();
            InitialSize();

            tick.Interval = 200;
            tick.Tick += delegate { OnTick(); };
            tick.Start();
        }

        static int P(float v) { return Theme.P(v); }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Frame.Apply(this); }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            RefreshAll(false);
        }

        // Başka bir araçtan dönünce (ör. kaldırma sonrası) kurulu sürümler tazelenir; GitHub'a en fazla 5 dakikada bir sorulur
        protected override void OnActivated(EventArgs e)
        {
            titleBar.Invalidate();
            base.OnActivated(e);
            if (!AnyBusy && !refreshing && lastRefresh != DateTime.MinValue)
            {
                foreach (var t in tools) Catalog.ReadInstalled(t);
                UpdateUi();
            }
            if (current != null) current.Activated();
        }

        bool AnyBusy
        {
            get { foreach (var t in tools) if (t.Busy) return true; return false; }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (AnyBusy && !ExitRequested)
            {
                e.Cancel = true;
                ConfirmDialog.Info(this, L.T("Kurulum sürüyor", "Setup in progress"), L.T("Kurulum bitince kapatabilirsin.", "You can close the app when the setup finishes."));
                return;
            }
            // İçerideki araçlar da düzgünce kapansın; süren işi olan sorar, vazgeçilirse Hub açık kalır
            foreach (var p in pages.ToArray())
            {
                if (!ExitRequested) ShowPage(p);
                if (!p.Form.IsDisposed) p.Form.Close();
                if (!p.Form.IsDisposed) { e.Cancel = true; return; }
            }
            ExitRequested = true;
            SavePlacement();
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.F5 && current == null) { RefreshAll(true); return true; }
            return base.ProcessCmdKey(ref msg, key);
        }

        public void RequestExit()
        {
            if (AnyBusy) return;
            ExitRequested = true;
            if (pages.Count == 0) { Close(); return; }
            foreach (var p in pages.ToArray()) p.Exit();      // sonuncusu kapanınca Hub da kapanır (PageClosed)
        }

        public void BringToFront2()
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            Activate();
            BringToFront();
        }

        void InitialSize()
        {
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            var frame = SizeFromClientSize(Size.Empty);
            MinimumSize = SizeFromClientSize(new Size(Math.Min(P(850), wa.Width - frame.Width), Math.Min(P(660), wa.Height - frame.Height)));
            ClientSize = new Size(Math.Min(P(1240), wa.Width - frame.Width), Math.Min(P(820), wa.Height - frame.Height));
            try
            {
                var p = cfg.Window.Split(',');
                if (p.Length == 5)
                {
                    var r = new Rectangle(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]), int.Parse(p[3]));
                    bool visible = false;
                    foreach (var sc in Screen.AllScreens)
                        if (sc.WorkingArea.IntersectsWith(new Rectangle(r.X + 40, r.Y + 10, Math.Max(1, r.Width - 80), 40))) visible = true;
                    if (visible && r.Width >= MinimumSize.Width && r.Height >= MinimumSize.Height)
                    {
                        StartPosition = FormStartPosition.Manual;
                        Bounds = r;
                        if (p[4] == "1") WindowState = FormWindowState.Maximized;
                    }
                }
            }
            catch { }
        }

        void SavePlacement()
        {
            var r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            cfg.Window = r.X + "," + r.Y + "," + r.Width + "," + r.Height + "," + (WindowState == FormWindowState.Maximized ? "1" : "0");
            cfg.Save();
        }

        // ------------------------------------------------------------------ Arayüz
        T Add<T>(T c) where T : Control
        {
            if (c.Font == DefaultFont || !(c is Label)) c.Font = Font;
            page.Controls.Add(c);
            return c;
        }

        FlatButton Btn(string text, BtnKind kind, EventHandler click)
        {
            var b = Add(new FlatButton(text, kind));
            b.Click += click;
            return b;
        }

        void BuildUi()
        {
            SuspendLayout();
            Font = new Font("Segoe UI", 9.5f);

            logo = new PictureBox();
            logo.SizeMode = PictureBoxSizeMode.Zoom;
            logo.BackColor = Color.Transparent;
            logo.Image = Theme.Logo();
            page.Controls.Add(logo);

            lblTitle = new Label();
            lblTitle.Text = AppInfo.Name;
            lblTitle.Font = new Font(Font.FontFamily, 15f, FontStyle.Bold);
            lblTitle.ForeColor = Theme.Text;
            lblTitle.AutoSize = true;
            page.Controls.Add(lblTitle);

            lblSub = new Label();
            lblSub.Text = L.T("Bütün Broken araçları tek pencerede.", "All the Broken tools in one window.");
            lblSub.ForeColor = Theme.Sub;
            lblSub.AutoSize = true;
            page.Controls.Add(lblSub);

            segLang = Add(new Seg());
            segLang.Items = new[] { "TR", "EN" };
            segLang.Font = new Font("Segoe UI", 8.5f);
            segLang.Selected = Math.Max(0, Array.IndexOf(L.Codes, L.Lang));
            segLang.Changed += delegate (int i)
            {
                if (AnyBusy || refreshing) { segLang.Selected = Array.IndexOf(L.Codes, L.Lang); return; }
                cfg.Lang = L.Codes[i];
                cfg.Save();
                L.Set(cfg.Lang);
                foreach (var p in pages) p.SetLang(L.Lang);
                BeginInvoke((MethodInvoker)RebuildUi);
            };
            btnAbout = Btn(L.T("Hakkında", "About"), BtnKind.Ghost, delegate { using (var a = new AboutDialog()) a.ShowDialog(this); });

            info = Add(new StatusBox());

            btnRefresh = Btn(L.T("Yenile", "Refresh"), BtnKind.Secondary, delegate { RefreshAll(true); });
            btnUpdateAll = Btn(L.T("Hepsini güncelle", "Update all"), BtnKind.Primary, delegate { UpdateAll(); });
            btnUpdateAll.Visible = false;
            tglPreviews = Add(new Toggle(L.T("Önizleme sürümleri", "Preview versions")));
            tglPreviews.Checked = cfg.Previews;
            tglPreviews.Changed += delegate (bool on)
            {
                cfg.Previews = on;
                cfg.Save();
                RefreshAll(false);
            };

            secTools = new Label();
            secTools.Text = L.Upper(L.T("Araçlar", "Tools"));
            secTools.ForeColor = Theme.Sub;
            secTools.BackColor = Color.Transparent;
            secTools.AutoSize = true;
            page.Controls.Add(secTools);
            secTools.Font = new Font(Font.FontFamily, 8f, FontStyle.Bold);

            cards.Clear();
            var listed = new List<Tool>(tools);
            listed.Insert(0, self);
            foreach (var t in listed)
            {
                var c = Add(new ToolCard(t, Font));
                var tt = t;
                c.Main.Click += delegate { MainAction(tt); };
                c.Open.Click += delegate { OpenTool(tt); };
                c.Remove.Click += delegate { Remove(tt); };
                c.Web.Click += delegate { Browse(tt.PageUrl != null && tt.HasUpdate ? tt.PageUrl : tt.Repo); };
                cards.Add(c);
            }

            lblFoot = new Label();
            lblFoot.Text = L.T("Kurulum paketleri GitHub sürümlerinden indirilir ve SHA-256 özetleriyle doğrulanır. Broken Hub kendisi yönetici izni istemez; izin isteyen araçlar için Windows sorar.",
                               "Setups are downloaded from the GitHub releases and checked against their SHA-256 sums. Broken Hub itself doesn't need administrator rights; Windows asks for the tools that do.");
            lblFoot.ForeColor = Theme.Sub;
            lblFoot.BackColor = Color.Transparent;
            lblFoot.Font = new Font(Font.FontFamily, 8.5f);
            page.Controls.Add(lblFoot);

            if (side.Items.Count == 0)
            {
                side.Items.Add(new SideBar.Item { Logo = Theme.Logo() });
                foreach (var t in tools) side.Items.Add(new SideBar.Item { Tool = t, Logo = ToolCard.LoadLogo(t) });
            }
            foreach (var i in side.Items) i.Text = i.Tool == null ? L.T("Ana sayfa", "Home") : i.Tool.ShortName;
            side.Font = Font;
            side.Text = side.AccessibleName = L.T("Menü", "Menu");

            UpdateUi();
            ResumeLayout();
            DoLayout();
        }

        void RebuildUi()
        {
            SuspendLayout();
            var old = new List<Control>();
            foreach (Control c in page.Controls) old.Add(c);
            page.Controls.Clear();
            foreach (var c in old) c.Dispose();
            BuildUi();
            ResumeLayout();
        }

        // Duyarlı düzen: içerik en fazla P(980) genişlikte ve ortada; pencere içerikten uzunsa dikeyde de ortalanır.
        // logo, ad ve dil/Hakkında düğmeleri sabit başlıkta (sayfayla birlikte oynamaz)
        void SetupHeader()
        {
            header.Logo = logo.Image;
            header.Title = lblTitle.Text;
            header.Subtitle = lblSub.Text;
            header.Font = Font;
            logo.Visible = lblTitle.Visible = lblSub.Visible = false;
            header.ClearActions();
            header.AddAction(btnAbout, P(90));
            header.AddAction(segLang, P(96));
            header.Invalidate();
        }

        void DoLayout()
        {
            if (lblFoot == null) return;
            int W = page.ClientSize.Width, H = page.ClientSize.Height;
            int pad = W < P(640) ? P(16) : P(28);
            int w = Math.Min(P(980), W - pad * 2);
            int x = (W - w) / 2;
            int height = Place(x, 0, w);
            bool fits = height + pad * 2 <= H;
            Place(x, pad - page.VerticalScroll.Value, w);   // hep üstten başlar: sayfa değişince bir şey kaymaz
            page.AutoScrollMinSize = fits ? Size.Empty : new Size(0, height + pad * 2);
            page.Invalidate();
        }

        int Place(int x, int y0, int w)
        {
            int y = y0;
            if (segLang.Parent != header) SetupHeader();
            bool narrow = w < P(600);

            info.SetBounds(x, y, w, info.Measure(w));
            y = info.Bottom + P(12);
            btnRefresh.SetBounds(x, y, P(130), P(38));
            btnUpdateAll.SetBounds(x + P(140), y, P(200), P(38));
            if (narrow) { y += P(46); tglPreviews.SetBounds(x, y, P(230), P(30)); y += P(44); }
            else { tglPreviews.SetBounds(x + w - P(230), y + P(4), P(230), P(30)); y += P(56); }

            secTools.Location = new Point(x, y);
            y += P(24);
            foreach (var c in cards)
            {
                c.Visible = !c.Tool.IsHub || ShowSelf;
                if (!c.Visible) continue;
                c.SetBounds(x, y, w, c.Measure(w));
                c.DoLayout();
                y = c.Bottom + P(12);
            }
            y += P(4);
            lblFoot.MaximumSize = new Size(w, 0);
            lblFoot.AutoSize = true;
            lblFoot.Location = new Point(x, y);
            return y + lblFoot.Height - y0;
        }


        // ------------------------------------------------------------------ Durum
        void UpdateUi()
        {
            int installed = 0, updates = 0, errors = 0;
            bool stale = false;
            foreach (var t in tools)
            {
                if (t.Installed != null) installed++;
                if (t.HasUpdate) updates++;
                if (t.FetchError != null) errors++;
                stale |= t.Stale;
            }
            string s;
            if (refreshing) { s = L.T("GitHub'daki son sürümlere bakılıyor…", "Checking the latest versions on GitHub…"); info.Kind = StatusKind.Active; }
            else
            {
                s = string.Format(L.T("{0} araç · {1} kurulu", "{0} tools · {1} installed"), tools.Count, installed);
                if (updates > 0) s += string.Format(L.T(" · {0} güncelleme var", " · {0} update(s) available"), updates);
                else if (installed > 0 && errors == 0) s += L.T(" · hepsi güncel", " · all up to date");
                if (errors > 0) s += L.T("\nBazı araçların son sürümüne bakılamadı; internet bağlantını kontrol edip Yenile'ye bas.", "\nCouldn't check some tools' latest version; check your connection and press Refresh.");
                else if (stale) s += L.T("\nGitHub'a şu an ulaşılamıyor; son bilinen sürümler gösteriliyor.", "\nCan't reach GitHub right now; showing the last known versions.");
                info.Kind = updates > 0 || errors > 0 ? StatusKind.Warn : StatusKind.Idle;
            }
            foreach (var t in tools) if (t.Busy) { s = t.Name + ": " + t.BusyText; info.Kind = StatusKind.Active; }
            if (self.Busy) { s = self.Name + ": " + self.BusyText; info.Kind = StatusKind.Active; }
            bool moved = cards.Count > 0 && cards[0].Visible != ShowSelf;
            if (info.Text != s || moved) { info.Text = s; DoLayout(); }
            info.Invalidate();

            btnRefresh.Enabled = !refreshing && !AnyBusy && !self.Busy;
            tglPreviews.Enabled = !refreshing && !AnyBusy;
            bool showAll = updates > 1;
            if (btnUpdateAll.Visible != showAll) btnUpdateAll.Visible = showAll;
            btnUpdateAll.Text = string.Format(L.T("Hepsini güncelle ({0})", "Update all ({0})"), updates);
            btnUpdateAll.Enabled = !AnyBusy && !refreshing;
            foreach (var c in cards) { c.Lock = refreshing || AnyBusy || self.Busy; c.Sync(); }
            side.Invalidate();
        }

        void OnTick()
        {
            double p = -1;
            bool busy = false;
            foreach (var t in tools) if (t.Busy) { busy = true; p = t.Progress; }
            if (self.Busy) { busy = true; p = self.Progress; }
            if (busy)
            {
                WinShell.Progress(Handle, Math.Max(0, p), p < 0 ? WinShell.Indeterminate : WinShell.Normal);
                foreach (var c in cards) c.Invalidate();
                UpdateUi();
            }
        }

        // ------------------------------------------------------------------ İşler
        // force: "Yenile"ye basıldı, GitHub'a kesin sorulur
        void RefreshAll(bool force)
        {
            if (refreshing || AnyBusy || self.Busy) return;
            refreshing = true;
            UpdateUi();
            bool previews = cfg.Previews;
            var t0 = new Thread(delegate ()
            {
                Catalog.CleanTemp();
                var all = new List<Tool>(tools);
                all.Add(self);
                Parallel.ForEach(all, t =>
                {
                    Catalog.ReadInstalled(t);
                    Catalog.FetchLatest(t, previews, force);
                });
                Ui(delegate
                {
                    refreshing = false;
                    lastRefresh = DateTime.Now;
                    UpdateUi();
                    var t = pending;
                    pending = null;
                    if (t != null) OpenTool(t);
                });
            });
            t0.IsBackground = true;
            t0.Start();
        }

        void Ui(MethodInvoker m)
        {
            try { if (!IsDisposed) BeginInvoke(m); } catch { }
        }

        void MainAction(Tool t)
        {
            if (t.IsHub) UpdateSelf();
            else if (t.Installed == null || t.HasUpdate) Install(t, null);
            else OpenTool(t);
        }

        // ------------------------------------------------------------------ Araçları açma
        // Hub'ın içinde çalışabilen araç burada, diğerleri kendi penceresinde açılır. Kurulu değilse önce kurulur.
        void OpenTool(Tool t)
        {
            var p = pages.Find(delegate (Page q) { return q.Tool == t; });
            if (p != null) { ShowPage(p); return; }
            if (t.Busy) { ShowPage(null); return; }
            Catalog.ReadInstalled(t);
            if (t.ExePath == null)
            {
                if (refreshing) { pending = t; ShowPage(null); return; }
                if (t.SetupUrl == null || AnyBusy || self.Busy) { ShowPage(null); return; }      // nedeni kartta yazar
                if (!ConfirmDialog.Ask(this, t.Name, t.Desc + L.T("\n\nBu araç henüz kurulu değil. Hub onu indirip kurar, sonra açar.", "\n\nThis tool isn't installed yet. The Hub downloads and installs it, then opens it.") +
                        (t.NeedsAdmin ? L.T(" Kurulum sırasında Windows yönetici izni ister.", " Windows asks for administrator rights during setup.") : ""), null, L.T("Kur ve aç", "Install and open"), false)) return;
                ShowPage(null);
                Install(t, delegate { if (t.ExePath != null && !t.LastFailed) OpenTool(t); });
                return;
            }
            if (t.Inside)
            {
                try
                {
                    bool old;
                    p = Page.Open(t, delegate (Tool x) { var q = pages.Find(delegate (Page z) { return z.Tool == x; }); if (q != null) { BringToFront2(); ShowPage(q); } }, out old);
                    if (p != null) { AddPage(p); return; }
                    if (!old) { UpdateUi(); return; }      // zaten kendi penceresinde açık, o öne geldi
                }
                catch (Exception ex)
                {
                    t.LastMessage = L.T("Hub'ın içinde açılamadı, kendi penceresinde açıldı: ", "Couldn't open inside the Hub, opened in its own window: ") + ex.Message;
                    t.LastFailed = true;
                }
            }
            Open(t);
        }

        void AddPage(Page p)
        {
            pages.Add(p);
            p.Tool.Hosted = true;
            p.Tool.LastMessage = "";
            p.Form.Visible = false;
            Controls.Add(p.Form);
            Controls.SetChildIndex(p.Form, 0);
            p.Form.Disposed += delegate { PageClosed(p); };
            ShowPage(p);
        }

        void PageClosed(Page p)
        {
            pages.Remove(p);
            p.Tool.Hosted = false;
            if (IsDisposed || Disposing) return;
            if (current == p) ShowPage(null);
            UpdateUi();
            if (ExitRequested && pages.Count == 0) Ui(Close);
        }

        void ShowPage(Page p)
        {
            current = p;
            SuspendLayout();
            header.Visible = page.Visible = p == null;
            foreach (var q in pages) if (q != p) q.Form.Visible = false;
            if (p != null) p.Form.Visible = true;
            ResumeLayout();
            side.Selected = p == null ? null : p.Tool;
            UpdateUi();
            Text = p == null ? AppInfo.Name + " " + AppInfo.Version : p.Tool.Name + " – " + AppInfo.Name;
            if (p == null) { DoLayout(); page.Focus(); return; }
            p.Form.Focus();
            p.Activated();
        }

        void SideMenu(Tool t, Point at)
        {
            var p = pages.Find(delegate (Page q) { return q.Tool == t; });
            var m = new ContextMenuStrip();
            m.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors()) { RoundedEdges = false };
            m.Font = Font;
            m.ShowImageMargin = false;
            MenuItem(m, t.ExePath != null ? L.T("Aç", "Open") : L.T("Kur ve aç", "Install and open"), t.ExePath != null || t.SetupUrl != null, delegate { OpenTool(t); });
            if (t.Inside && t.ExePath != null) MenuItem(m, L.T("Ayrı pencerede aç", "Open in its own window"), !t.Busy, delegate
            {
                if (p == null) { Open(t); return; }
                p.Form.Disposed += delegate { Ui(delegate { Open(t); }); };
                p.Form.Close();
            });
            if (p != null) MenuItem(m, L.T("Kapat", "Close"), true, delegate { p.Form.Close(); });
            m.Items.Add(new ToolStripSeparator());
            MenuItem(m, L.T("GitHub sayfası", "GitHub page"), true, delegate { Browse(t.Repo); });
            m.Closed += delegate { Ui(m.Dispose); };
            m.Show(side, at);
        }

        static void MenuItem(ContextMenuStrip m, string text, bool on, MethodInvoker click)
        {
            var i = new ToolStripMenuItem(text);
            i.ForeColor = on ? Theme.Text : Theme.Sub;
            i.Enabled = on;
            i.Padding = new Padding(0, P(3), 0, P(3));
            i.Click += delegate { click(); };
            m.Items.Add(i);
        }

        protected override void OnResizeEnd(EventArgs e) { base.OnResizeEnd(e); if (current != null) current.Form.Invalidate(true); }
        protected override void OnClientSizeChanged(EventArgs e)
        {
            int w = ClientSize.Width < P(980) ? SideBar.Slim : SideBar.Wide;
            if (ClientSize.Width > 0 && side.Width != w) side.Width = w;
            base.OnClientSizeChanged(e);
        }

        bool ShowSelf { get { return self.HasUpdate || self.Busy; } }

        // Hub'ın kendisi: paketi indirir, doğrular, kurulumu başlatır. Kurulum Hub'ı kapatıp yeni sürümle yeniden açar.
        void UpdateSelf()
        {
            if (self.Portable || self.SetupUrl == null) { Browse(self.PageUrl ?? self.Repo + "/releases"); return; }
            if (AnyBusy) return;
            self.Busy = true;
            self.Progress = 0;
            self.LastMessage = "";
            self.BusyText = L.T("İndiriliyor…", "Downloading…");
            UpdateUi();
            var th = new Thread(delegate ()
            {
                string msg;
                try
                {
                    bool sumsMissing;
                    string file = Catalog.Download(self, delegate (double f) { self.Progress = f; self.BusyText = L.T("İndiriliyor… ", "Downloading… ") + (int)(f * 100) + "%"; }, out sumsMissing);
                    if (sumsMissing) throw new Exception(L.T("Bu sürümle SHA256SUMS.txt gelmemiş, indirilen dosya doğrulanamadı.", "This release has no SHA256SUMS.txt, so the download couldn't be verified."));
                    self.Progress = -1;
                    self.BusyText = L.T("Kuruluyor; Broken Hub kapanıp yeni sürümle açılacak…", "Installing; Broken Hub will close and reopen as the new version…");
                    Catalog.RunSelfSetup(file);
                    msg = L.T("Güncelleme tamamlanamadı, yeniden dene.", "The update didn't finish; try again.");
                }
                catch (Exception ex) { msg = ex.Message; }
                Ui(delegate
                {
                    self.Busy = false;
                    self.Progress = -1;
                    self.LastMessage = msg;
                    self.LastFailed = true;
                    WinShell.Progress(Handle, 0, WinShell.Error);
                    UpdateUi();
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        void Install(Tool t, Action done)
        {
            if (t.Busy || t.SetupUrl == null) { if (done != null) done(); return; }
            bool reopen = t.Hosted;      // Hub'ın içinde açıkken güncellenirse kurulumdan sonra yeniden açılır
            if ((t.Running || t.Hosted) && t.HasUpdate)
            {
                if (!ConfirmDialog.Ask(this, t.Name, L.T("Araç şu an açık. Güncelleme onu kapatıp yeni sürümü kuracak. Devam edilsin mi?", "The tool is running. Updating will close it and install the new version. Continue?"),
                    null, L.T("Güncelle", "Update"), false)) { if (done != null) done(); return; }
            }
            t.Busy = true;
            t.Progress = 0;
            t.LastMessage = "";
            t.BusyText = L.T("İndiriliyor…", "Downloading…");
            UpdateUi();
            var th = new Thread(delegate ()
            {
                string msg = null;
                bool failed = false;
                try
                {
                    bool sumsMissing;
                    string file = Catalog.Download(t, delegate (double f)
                    {
                        t.Progress = f;
                        t.BusyText = L.T("İndiriliyor… ", "Downloading… ") + (int)(f * 100) + "%";
                    }, out sumsMissing);
                    bool go = true;
                    if (sumsMissing)
                    {
                        Invoke((MethodInvoker)delegate
                        {
                            go = ConfirmDialog.Ask(this, L.T("Özet dosyası yok", "No checksum file"),
                                L.T("Bu sürümle SHA256SUMS.txt gelmemiş, indirilen dosya doğrulanamadı. Yine de kurulsun mu?",
                                    "This release has no SHA256SUMS.txt, so the download couldn't be verified. Install anyway?"),
                                null, L.T("Kur", "Install"), true);
                        });
                    }
                    if (!go) { try { System.IO.File.Delete(file); } catch { } msg = L.T("Kurulum iptal edildi.", "Setup cancelled."); }
                    else
                    {
                        t.Progress = -1;
                        t.BusyText = t.NeedsAdmin ? L.T("Kuruluyor… (Windows yönetici izni isteyebilir)", "Installing… (Windows may ask for administrator rights)") : L.T("Kuruluyor…", "Installing…");
                        int code;
                        if (!Catalog.RunSetup(file, out code)) msg = L.T("Yönetici izni verilmedi, kurulum yapılmadı.", "Administrator rights weren't given; nothing was installed.");
                        else
                        {
                            Catalog.ReadInstalled(t);
                            if (code == 0) msg = string.Format(L.T("{0} kuruldu.", "{0} installed."), t.Installed ?? t.Latest);
                            else { failed = true; msg = string.Format(L.T("Kurulum {0} koduyla bitti.", "Setup ended with code {0}."), code); }
                        }
                    }
                }
                catch (Exception ex) { failed = true; msg = ex.Message; }
                Ui(delegate
                {
                    t.Busy = false;
                    t.Progress = -1;
                    t.LastMessage = msg ?? "";
                    t.LastFailed = failed;
                    WinShell.Progress(Handle, 0, failed ? WinShell.Error : WinShell.NoProgress);
                    if (failed) WinShell.Flash(Handle);
                    UpdateUi();
                    if (reopen && !failed && !t.Hosted) OpenTool(t);
                    if (done != null) done();
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        void UpdateAll()
        {
            var queue = new Queue<Tool>();
            foreach (var t in tools) if (t.HasUpdate) queue.Enqueue(t);
            Action next = null;
            next = delegate { if (queue.Count > 0) Install(queue.Dequeue(), next); };
            next();
        }

        void Open(Tool t)
        {
            try { Catalog.Launch(t); t.LastMessage = ""; }
            catch (Exception ex)
            {
                t.LastMessage = L.T("Açılamadı: ", "Couldn't open: ") + ex.Message;
                t.LastFailed = true;
            }
            UpdateUi();
        }

        void Remove(Tool t)
        {
            if (t.Busy) return;
            t.Busy = true;
            t.Progress = -1;
            t.BusyText = L.T("Kaldırma aracı açık…", "Uninstaller is open…");
            UpdateUi();
            var th = new Thread(delegate ()
            {
                string msg = "";
                bool failed = false;
                try
                {
                    if (!Catalog.RunUninstall(t)) msg = L.T("Kaldırma iptal edildi.", "Uninstall cancelled.");
                    Catalog.ReadInstalled(t);
                    if (t.Installed == null) msg = L.T("Kaldırıldı.", "Removed.");
                }
                catch (Exception ex) { failed = true; msg = ex.Message; }
                Ui(delegate
                {
                    t.Busy = false;
                    t.LastMessage = msg;
                    t.LastFailed = failed;
                    WinShell.Progress(Handle, 0, WinShell.NoProgress);
                    UpdateUi();
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        static void Browse(string url)
        {
            try { System.Diagnostics.Process.Start(url); } catch { }
        }
    }

    // ------------------------------------------------------------------ Araç kartı
    class ToolCard : Ctl
    {
        public readonly Tool Tool;
        public readonly FlatButton Main, Open, Remove, Web;
        public bool Lock;
        readonly Image logo;
        readonly Font bold, small, btnBold;

        public ToolCard(Tool t, Font f)
        {
            Tool = t;
            Font = f;
            Cursor = Cursors.Default;
            bold = new Font(f.FontFamily, 12f, FontStyle.Bold);
            small = new Font(f.FontFamily, 8.5f);
            btnBold = new Font(f, FontStyle.Bold);
            logo = LoadLogo(t);
            Main = Child(new FlatButton("", BtnKind.Primary));
            Open = Child(new FlatButton(L.T("Aç", "Open"), BtnKind.Secondary));
            Remove = Child(new FlatButton(L.T("Kaldır", "Uninstall"), BtnKind.DangerGhost));
            Web = Child(new FlatButton("GitHub", BtnKind.Ghost));
        }

        public static Image LoadLogo(Tool t)
        {
            try
            {
                using (var s = typeof(ToolCard).Assembly.GetManifestResourceStream("BrokenHub.tool-" + t.Key + ".png"))
                    return s == null ? null : new Bitmap(s);
            }
            catch { return null; }
        }

        FlatButton Child(FlatButton b)
        {
            b.Font = Font;
            Controls.Add(b);
            return b;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { bold.Dispose(); small.Dispose(); btnBold.Dispose(); if (logo != null) logo.Dispose(); }
            base.Dispose(disposing);
        }

        static int P(float v) { return Theme.P(v); }

        int ButtonsWidth
        {
            get
            {
                int w = 0;
                foreach (var b in new[] { Web, Remove, Open, Main }) if (b.Visible) w += b.Width + P(8);
                return w;
            }
        }

        public int Measure(int width)
        {
            int textW = Math.Max(P(200), width - P(108) - ButtonsWidth - P(16));
            using (var g = CreateGraphics())
            {
                var s = g.MeasureString(Tool.Desc, Font, textW);
                int h = P(16) + bold.Height + P(4) + (int)Math.Ceiling(s.Height) + P(8) + Font.Height + P(18);
                if (Tool.LastMessage != "" && !Tool.Busy) h += small.Height + P(4);
                return Math.Max(P(112), h);
            }
        }

        // Düğme metinleri ve görünürlüğü duruma göre
        public void Sync()
        {
            var t = Tool;
            bool installed = t.Installed != null;
            if (!installed) { Main.Text = L.T("Kur", "Install"); Main.Visible = t.SetupUrl != null; }
            else if (t.HasUpdate) { Main.Text = L.T("Güncelle", "Update") + " → " + t.Latest; Main.Visible = true; }
            else { Main.Text = L.T("Aç", "Open"); Main.Visible = true; }
            Open.Visible = installed && t.HasUpdate;
            Remove.Visible = installed && !string.IsNullOrEmpty(t.Uninstall);
            if (t.IsHub) { Open.Visible = Remove.Visible = false; if (t.Portable) Main.Text = L.T("İndir", "Download") + " → " + t.Latest; }
            Main.Enabled = Open.Enabled = Remove.Enabled = !Lock;
            if (installed && !t.HasUpdate) Main.Enabled = !t.Busy && t.ExePath != null;
            Open.Enabled = Open.Enabled && t.ExePath != null;
            DoLayout();
            Invalidate();
        }

        public void DoLayout()
        {
            int h = P(38), y = (Height - h) / 2, x = Width - P(18);
            foreach (var b in new[] { Main, Open, Remove, Web })
            {
                if (!b.Visible) continue;
                int w;
                using (var g = CreateGraphics()) w = Math.Max(P(b == Main ? 120 : 84), (int)g.MeasureString(b.Text, b.Kind == BtnKind.Primary ? btnBold : Font).Width + P(32));
                x -= w;
                b.SetBounds(x, y, w, h);
                x -= P(8);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = Theme.Prep(e, this);
            var t = Tool;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Glass.Card(g, r, P(12), t.HasUpdate ? Theme.Warn : Color.Empty);

            int lx = P(20), ls = P(64);
            if (logo != null)
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(logo, lx, (Height - ls) / 2, ls, ls);
            }

            int tx = P(108), textW = Math.Max(P(200), Width - tx - ButtonsWidth - P(16)), y = P(16);
            Theme.Draw(g, t.Name, bold, new RectangleF(tx, y, textW, bold.Height + P(4)), Theme.Text, StringAlignment.Near, StringAlignment.Near, false);
            y += bold.Height + P(4);
            var ds = g.MeasureString(t.Desc, Font, textW);
            Theme.Draw(g, t.Desc, Font, new RectangleF(tx, y, textW, ds.Height + P(2)), Theme.Sub, StringAlignment.Near, StringAlignment.Near, true);
            y += (int)Math.Ceiling(ds.Height) + P(8);

            // Durum satırı
            string st; Color sc;
            if (t.Busy) { st = t.BusyText; sc = Theme.Accent; }
            else if (t.Installed == null)
            {
                st = L.T("Kurulu değil", "Not installed");
                if (t.Latest != null) st += L.T(" · son sürüm ", " · latest ") + t.Latest + (t.LatestPre ? L.T(" (önizleme)", " (preview)") : "");
                sc = Theme.Sub;
            }
            else if (t.HasUpdate)
            {
                st = L.T("Kurulu ", "Installed ") + t.Installed + L.T(" · yeni sürüm ", " · new version ") + t.Latest + (t.LatestPre ? L.T(" (önizleme)", " (preview)") : "");
                sc = Theme.Warn;
            }
            else
            {
                st = L.T("Kurulu ", "Installed ") + t.Installed + (t.Latest != null ? L.T(" · güncel", " · up to date") : "");
                sc = Theme.Ok;
            }
            if (!t.Busy && (t.Running || t.Hosted)) st += L.T(" · açık", " · running");
            if (!t.Busy && t.OnlyPre) st += L.T(" · daha betada; görmek için Önizleme sürümleri'ni aç", " · still in beta; turn on Preview versions to see it");
            if (!t.Busy && t.FetchError != null) st += " · " + t.FetchError;
            if (!t.Busy && !t.IsHub && t.Installed != null) st += t.Inside ? L.T(" · burada açılır", " · opens here") : L.T(" · kendi penceresinde açılır", " · opens in its own window");
            if (!t.Busy && t.NeedsAdmin && (t.Installed == null || t.HasUpdate)) st += L.T(" · kurulurken yönetici izni ister", " · setup needs administrator rights");
            float d = P(8), cy = y + Font.Height / 2f;
            using (var b = new SolidBrush(sc)) g.FillEllipse(b, tx, cy - d / 2, d, d);
            Theme.Draw(g, st, Font, new RectangleF(tx + P(16), y, textW - P(16), Font.Height + P(4)), Theme.Mix(sc, Theme.Text, 0.35f), StringAlignment.Near, StringAlignment.Near, false);
            y += Font.Height + P(4);

            if (!t.Busy && t.LastMessage != "")
                Theme.Draw(g, t.LastMessage, small, new RectangleF(tx, y, textW, small.Height + P(4)), t.LastFailed ? Theme.Danger : Theme.Ok, StringAlignment.Near, StringAlignment.Near, false);

            // İlerleme çubuğu
            if (t.Busy)
            {
                var bar = new RectangleF(P(12), Height - P(7), Width - P(24), P(3));
                Theme.Fill(g, bar, P(1.5f), Theme.Field);
                if (t.Progress >= 0)
                    Theme.Fill(g, new RectangleF(bar.X, bar.Y, Math.Max(P(3), bar.Width * (float)t.Progress), bar.Height), P(1.5f), Theme.Accent);
                else
                {
                    float seg = bar.Width * 0.25f, pos = (float)((Environment.TickCount % 1600) / 1600.0) * (bar.Width + seg) - seg;
                    float a = Math.Max(bar.X, bar.X + pos), b2 = Math.Min(bar.Right, bar.X + pos + seg);
                    if (b2 > a) Theme.Fill(g, new RectangleF(a, bar.Y, b2 - a, bar.Height), P(1.5f), Theme.Accent);
                }
            }
        }
    }
}
