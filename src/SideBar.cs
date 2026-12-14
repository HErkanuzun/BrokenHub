using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BrokenHub
{
    /// <summary>Soldaki menü: ana sayfa ve araçlar. Dar pencerede yalnızca simgeler kalır.</summary>
    class SideBar : Ctl
    {
        public class Item
        {
            public Tool Tool;       // null: ana sayfa
            public Image Logo;
            public string Text;
        }

        public readonly List<Item> Items = new List<Item>();
        public Tool Selected;
        public event Action<Tool> Picked;
        public event Action<Tool, Point> Menu;
        readonly ToolTip tip = new ToolTip();
        int hot = -1, down = -1;
        string tipText = "";

        public static int Wide { get { return Theme.P(212); } }
        public static int Slim { get { return Theme.P(68); } }
        bool IsSlim { get { return Width < Theme.P(140); } }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { tip.Dispose(); foreach (var i in Items) if (i.Logo != null) i.Logo.Dispose(); }
            base.Dispose(disposing);
        }

        Rectangle Box(int i)
        {
            int h = Theme.P(46), y = Theme.P(8) + i * (h + Theme.P(4));
            if (i > 0) y += Theme.P(18);      // ana sayfa ile araçlar arası
            return new Rectangle(Theme.P(10), y, Width - Theme.P(20), h);
        }

        int Hit(Point p) { for (int i = 0; i < Items.Count; i++) if (Box(i).Contains(p)) return i; return -1; }

        /// <summary>Simgenin yanındaki işaretin anlamı; ipucu olarak da gösterilir.</summary>
        static string State(Tool t)
        {
            if (t == null) return "";
            if (t.Busy) return t.BusyText;
            if (t.Installed == null) return t.Latest == null ? L.T("Kurulu değil", "Not installed") : L.T("Kurulu değil; tıklayınca kurulur", "Not installed; click to install");
            string s = t.Inside ? L.T("Burada açılır", "Opens here") : L.T("Kendi penceresinde açılır", "Opens in its own window");
            if (t.Hosted || t.Running) s = L.T("Açık", "Running");
            return t.HasUpdate ? s + L.T(" · yeni sürüm var", " · update available") : s;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = Hit(e.Location);
            if (h == hot) return;
            hot = h;
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            string s = "";
            if (h >= 0) { s = State(Items[h].Tool); if (IsSlim) s = Items[h].Text + (s == "" ? "" : "\n" + s); }
            if (s != tipText) tip.SetToolTip(this, tipText = s);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { hot = down = -1; base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = Hit(e.Location); base.OnMouseDown(e); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int i = Hit(e.Location);
            bool same = i >= 0 && i == down;
            down = -1;
            if (!same) return;
            var t = Items[i].Tool;
            if (e.Button == MouseButtons.Left && Picked != null) Picked(t);
            else if (e.Button == MouseButtons.Right && t != null && Menu != null) Menu(t, e.Location);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = Theme.Prep(e, this);
            using (var b = new SolidBrush(Color.FromArgb(70, 6, 8, 12))) g.FillRectangle(b, ClientRectangle);
            using (var p = new Pen(Color.FromArgb(26, 255, 255, 255))) g.DrawLine(p, Width - 1, 0, Width - 1, Height);
            bool slim = IsSlim;
            for (int i = 0; i < Items.Count; i++)
            {
                var it = Items[i];
                var t = it.Tool;
                Rectangle r = Box(i);
                bool sel = t == Selected;
                if (sel || i == hot) Theme.Fill(g, r, Theme.P(12), sel ? Color.FromArgb(46, Theme.Accent) : Color.FromArgb(16, 255, 255, 255));
                if (sel) Theme.Fill(g, new RectangleF(r.X, r.Y + Theme.P(12), Theme.P(3), r.Height - Theme.P(24)), Theme.P(1.5f), Theme.Accent);

                int ls = Theme.P(30), lx = slim ? r.X + (r.Width - ls) / 2 : r.X + Theme.P(12), ly = r.Y + (r.Height - ls) / 2;
                bool off = t != null && t.Installed == null;
                if (it.Logo != null)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    var dst = new Rectangle(lx, ly, ls, ls);
                    if (!off) g.DrawImage(it.Logo, dst);
                    else using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = 0.45f });
                        g.DrawImage(it.Logo, dst, 0, 0, it.Logo.Width, it.Logo.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                float mx = r.Right - Theme.P(18), my = r.Y + r.Height / 2f;
                if (!slim)
                    using (var f = new Font(Font.FontFamily, 10f, sel ? FontStyle.Bold : FontStyle.Regular))
                        Theme.Draw(g, it.Text, f, new RectangleF(lx + ls + Theme.P(12), r.Y, mx - Theme.P(10) - lx - ls - Theme.P(12), r.Height), off ? Theme.Sub : Theme.Text, StringAlignment.Near, StringAlignment.Center, false);
                if (t == null) continue;

                // İşaret: turuncu nokta = güncelleme, yeşil nokta = açık, ↗ = kendi penceresinde, ↓ = kurulacak
                if (slim) { mx = lx + ls; my = ly + Theme.P(2); }
                if (t.Busy || t.HasUpdate || t.Hosted || t.Running)
                {
                    float d = Theme.P(8);
                    using (var b = new SolidBrush(t.Busy || !t.HasUpdate ? Theme.Ok : Theme.Warn)) g.FillEllipse(b, mx - d / 2, my - d / 2, d, d);
                }
                else if (!slim && (off || !t.Inside))
                {
                    float s = Theme.P(4);
                    using (var p = new Pen(Color.FromArgb(150, Theme.Sub), Theme.P(1.5f)))
                    {
                        p.StartCap = p.EndCap = LineCap.Round;
                        if (off)
                        {
                            g.DrawLine(p, mx, my - s - 1, mx, my + s - 1);
                            g.DrawLines(p, new[] { new PointF(mx - s, my - 1), new PointF(mx, my + s - 1), new PointF(mx + s, my - 1) });
                            g.DrawLine(p, mx - s, my + s + Theme.P(2), mx + s, my + s + Theme.P(2));
                        }
                        else
                        {
                            g.DrawLine(p, mx - s, my + s, mx + s, my - s);
                            g.DrawLines(p, new[] { new PointF(mx - s + Theme.P(2), my - s), new PointF(mx + s, my - s), new PointF(mx + s, my + s - Theme.P(2)) });
                        }
                    }
                }
            }
        }
    }
}
