using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace BrokenHub
{
    /// <summary>
    /// Hub'ın içinde çalışabilen araçlar. Aracın kendi exe'si belleğe yüklenir (dosyası kilitlenmez, açıkken güncellenebilir) ve
    /// içindeki Plugin sınıfından ana penceresi istenir. Plugin sınıfı olmayan ya da yönetici izniyle / arka planda
    /// çalışması gereken araçlar kendi penceresinde açılır.
    /// </summary>
    class Page
    {
        const int Api = 1;

        public readonly Tool Tool;
        public Form Form;
        readonly Type plugin;

        Page(Tool t, Type p) { Tool = t; plugin = p; }

        class Loaded { public string Stamp; public Type Plugin; }
        static readonly Dictionary<string, Loaded> cache = new Dictionary<string, Loaded>();

        static Type Find(Tool t)
        {
            string path = t.ExePath;
            if (path == null) return null;
            var fi = new FileInfo(path);
            string stamp = path + "|" + fi.LastWriteTimeUtc.Ticks + "|" + fi.Length;
            Loaded l;
            if (cache.TryGetValue(t.Key, out l) && l.Stamp == stamp) return l.Plugin;
            l = new Loaded { Stamp = stamp };
            var type = Assembly.Load(File.ReadAllBytes(path)).GetType(Path.GetFileNameWithoutExtension(t.Exe) + ".Plugin");
            var api = type == null ? null : type.GetField("Api");
            if (api != null && Api.Equals(api.GetRawConstantValue())) l.Plugin = type;
            cache[t.Key] = l;
            return l.Plugin;
        }

        /// <summary>Aracı açar. unsupported: kurulu sürüm Hub'ın içinde çalışmayı bilmiyor. Araç zaten kendi penceresinde açıksa o pencere öne gelir, null döner.</summary>
        public static Page Open(Tool t, Action<Tool> show, out bool unsupported)
        {
            var type = Find(t);
            unsupported = type == null;
            if (unsupported) return null;
            var p = new Page(t, type);
            p.Form = (Form)p.Call("Create", t.ExePath, L.Lang, (Action)delegate { show(t); });
            return p.Form == null ? null : p;
        }

        object Call(string name, params object[] args)
        {
            try { return plugin.GetMethod(name, BindingFlags.Public | BindingFlags.Static).Invoke(null, args); }
            catch (TargetInvocationException ex) { throw ex.InnerException ?? ex; }
        }

        public void SetLang(string code) { Call("SetLang", code); }
        public void Activated() { Call("Activated"); }
        public void Exit() { Call("Exit"); }
    }
}
