using System;
using System.Threading;
using System.Windows.Forms;

namespace BrokenHub
{
    static class Program
    {
        const string MutexName = "BrokenHub_SingleInstance";
        const string ShowEvent = "BrokenHub_Show", ExitEvent = "BrokenHub_Exit";

        static bool Signal(string name)
        {
            try { using (var e = EventWaitHandle.OpenExisting(name)) return e.Set(); }
            catch { return false; }
        }

        [STAThread]
        static void Main(string[] args)
        {
            // Kurulum paketi dosyaları değiştirmeden önce çalışan kopyayı düzgünce kapatır
            if (Array.IndexOf(args, "--exit") >= 0)
            {
                if (Signal(ExitEvent))
                    using (var m = new Mutex(false, MutexName))
                    {
                        try { if (m.WaitOne(30000)) m.ReleaseMutex(); }
                        catch (AbandonedMutexException) { }
                    }
                Environment.Exit(0);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var cfg = Settings.Load();
            if (cfg.Lang != "") L.Set(cfg.Lang);
            // İçeride açılan bir araçtaki hata Hub'ı kapatmasın
            Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e)
            {
                ConfirmDialog.Info(Form.ActiveForm, L.T("Beklenmeyen hata", "Unexpected error"),
                    e.Exception.Message + L.T("\n\nÇalışmaya devam edebilirsin. Sorun sürerse aracı sol menüde sağ tıklayıp kapat ve yeniden aç.", "\n\nYou can keep working. If it keeps happening, right-click the tool in the menu, close it and open it again."));
            };

            // "Yönetici olarak yeniden aç" ile başlatılan kopya, eskisinin kapanmasını bekler
            bool elevated = Array.IndexOf(args, "--elevated") >= 0;
            using (var mtx = new Mutex(false, MutexName))
            {
                bool owned;
                try { owned = mtx.WaitOne(elevated ? 15000 : 0); }
                catch (AbandonedMutexException) { owned = true; }
                if (!owned)
                {
                    // Zaten açık: o pencere öne getirilir
                    if (!Signal(ShowEvent))
                        MessageBox.Show(L.T("Broken Hub zaten açık.", "Broken Hub is already running."), AppInfo.Name);
                    return;
                }

                try
                {
                    using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEvent))
                    using (var exit = new EventWaitHandle(false, EventResetMode.AutoReset, ExitEvent))
                    {
                        var form = new MainForm(cfg);
                        var listener = new Thread(delegate ()
                        {
                            var handles = new WaitHandle[] { show, exit };
                            while (true)
                            {
                                int i;
                                try { i = WaitHandle.WaitAny(handles); } catch { return; }
                                try
                                {
                                    if (i == 0) form.BeginInvoke((MethodInvoker)form.BringToFront2);
                                    else form.BeginInvoke((MethodInvoker)form.RequestExit);
                                }
                                catch { return; }
                            }
                        });
                        listener.IsBackground = true;
                        listener.Start();
                        Application.Run(form);
                    }
                }
                finally { mtx.ReleaseMutex(); }
            }
        }
    }
}
