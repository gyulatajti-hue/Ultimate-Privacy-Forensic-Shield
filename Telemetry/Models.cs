using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Text;

namespace Telemetry
{
    // --- ÚJ: PROFESSZIONÁLIS LOKALIZÁCIÓS (NYELVI) MOTOR (Alapértelmezett: Angol) ---
    public static class Lang
    {
        private static Dictionary<string, string> _translations = new Dictionary<string, string>();
        public static string CurrentLanguage = "en"; // Alapértelmezett nyelv az angol

        // Betölti a megadott .lan fájlt a program mappájából (pl. "hu.lan")
        public static void Load(string langCode)
        {
            CurrentLanguage = langCode;
            _translations.Clear();
            string path = Path.Combine(Application.StartupPath, langCode + ".lan");

            if (File.Exists(path))
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    // Üres sorok és kommentek (#) figyelmen kívül hagyása
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;

                    int idx = line.IndexOf('=');
                    if (idx > 0)
                    {
                        string key = line.Substring(0, idx).Trim();
                        // A \n karaktereket valódi sortöréssé alakítjuk, hogy a MessageBox-ok is működjenek
                        string val = line.Substring(idx + 1).Trim().Replace("\\n", "\n");
                        _translations[key] = val;
                    }
                }
            }
        }

        // T = Translate (Fordítás). Ha a kulcs létezik a .lan fájlban (pl. magyarul), visszaadja. Ha nem, marad az angol fallback.
        public static string T(string key, string fallback)
        {
            return _translations.TryGetValue(key, out string val) ? val : fallback;
        }
    }

    // A 1. fül (Tiltások) adatstruktúrája
    public class PrivacyItem
    {
        public string Name { get; }
        public string Description { get; }
        public Func<int> CheckFunction { get; }
        public Action<bool> ApplyFunction { get; }

        public PrivacyItem(string n, string d, Func<int> chk, Action<bool> app)
        {
            Name = n; Description = d; CheckFunction = chk; ApplyFunction = app;
        }
    }

    // A 2. fül (Takarítás) adatstruktúrája
    public class CleanupItem
    {
        public string Name { get; }
        public string Description { get; }
        public Action CleanAction { get; }
        public bool DefaultChecked { get; }

        public CleanupItem(string n, string d, Action act, bool defaultChecked = true)
        {
            Name = n; Description = d; CleanAction = act; DefaultChecked = defaultChecked;
        }
    }

    // A 3. fül (Bloatware) adatstruktúrája
    public class BloatwareItem
    {
        public string Name { get; }
        public string SearchTerm { get; }
        public string Reason { get; } // ÚJ OSZLOP: Magyarázat
        public bool IsWin32 { get; }
        public bool DefaultChecked { get; }

        public BloatwareItem(string n, string s, string r, bool isWin32 = false, bool dc = false)
        {
            Name = n; SearchTerm = s; Reason = r; IsWin32 = isWin32; DefaultChecked = dc;
        }
    }
}