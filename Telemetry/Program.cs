using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Telemetry
{
    static class Program
    {
        // Egyedi azonosító a programhoz (A Mutex ez alapján tudja, hogy fut-e már a program)
        private static readonly string appGuid = "UltimatePrivacyShield-V26-3-Mutex-Guid";

        [STAThread]
        static void Main(string[] args)
        {
            // A változó explicit deklarálása a CS0165 hiba elkerülése végett
            bool createdNew;

            // --- ÚJ: MUTEX VÉDELEM (CSAK 1 PÉLDÁNY FUTHAT) ---
            using (Mutex mutex = new Mutex(false, "Global\\" + appGuid, out createdNew))
            {
                // Ha a Mutex már létezik, az azt jelenti, hogy fut a program
                if (!createdNew)
                {
                    if (args.Length == 0 || args[0].ToLower() != "/silent")
                    {
                        // Itt még nincs nyelv betöltve, de maradjon angol/magyar fallback
                        MessageBox.Show("The program is already running! / A program már fut a háttérben!", "Warning / Figyelem", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    return; // Azonnali kilépés
                }

                // --- ÚJ: NYELVI MOTOR BETÖLTÉSE A SETTINGS.TXT-BÕL ---
                string configPath = Path.Combine(Application.StartupPath, "settings.txt");
                string targetLang = "en"; // Alapértelmezett nyelv az ANGOL

                if (File.Exists(configPath))
                {
                    foreach (var line in File.ReadAllLines(configPath))
                    {
                        if (line.Trim().StartsWith("Language="))
                        {
                            targetLang = line.Split('=')[1].Trim().ToLower();
                            break;
                        }
                    }
                }

                // Betöltjük a nyelvi fájlt (pl. hu.lan, ha "hu" lett kiválasztva)
                Lang.Load(targetLang);

                ApplicationConfiguration.Initialize();

                // --- MAC-CÍM HAMISÍTÓ MÓD (/MACSPOOF) ---
                if (args.Length > 0 && args[0].ToLower() == "/macspoof")
                {
                    if (SystemUtils.IsAdministrator())
                    {
                        string psMac = "$mac = '{0:X2}{1:X2}{2:X2}{3:X2}{4:X2}{5:X2}' -f (Get-Random -Min 0 -Max 256), (Get-Random -Min 0 -Max 256), (Get-Random -Min 0 -Max 256), (Get-Random -Min 0 -Max 256), (Get-Random -Min 0 -Max 256), (Get-Random -Min 0 -Max 256); $mac = $mac.Remove(1,1).Insert(1, '2'); Get-NetAdapter | Where-Object Status -eq 'Up' | Set-NetAdapterAdvancedProperty -DisplayName 'Network Address' -DisplayValue $mac -ErrorAction SilentlyContinue";
                        SystemUtils.RunProcess("powershell.exe", $"-NoProfile -WindowStyle Hidden -Command \"{psMac}\"", 30000);
                    }
                    return;
                }

                // --- ÕRKUTYA MÓD (SILENT WATCHDOG) ---
                if (args.Length > 0 && args[0].ToLower() == "/silent")
                {
                    if (SystemUtils.IsAdministrator())
                    {
                        var privacyItems = DataRepository.GetPrivacyItems();
                        var config = new Dictionary<string, bool>();
                        string currentSection = "";

                        if (File.Exists(configPath))
                        {
                            foreach (var line in File.ReadAllLines(configPath))
                            {
                                string trimLine = line.Trim();
                                if (trimLine.StartsWith("[") && trimLine.EndsWith("]"))
                                {
                                    currentSection = trimLine.Substring(1, trimLine.Length - 2);
                                    continue;
                                }

                                var p = trimLine.Split('=');
                                if (p.Length == 2 && bool.TryParse(p[1], out bool b))
                                {
                                    config[currentSection + "_" + p[0]] = b;
                                }
                            }
                        }

                        foreach (var item in privacyItems)
                        {
                            string key = "Privacy_Tiltasok_" + item.Name;
                            bool shouldApply = config.ContainsKey(key) ? config[key] : true;
                            try { item.ApplyFunction(shouldApply); } catch { }
                        }
                    }
                    return;
                }

                // --- NORMÁL MÓD (Grafikus felület) ---

                // ÚJ: Kemény blokkolás, ha nincs rendszergazdai jog, angol alapértelmezéssel
                if (!SystemUtils.IsAdministrator())
                {
                    string msg = Lang.T("Err_AdminReq", "ERROR: Administrative privileges (Run as Administrator) are required to run this program!\n\nPlease right-click the program icon and select 'Run as administrator'.");
                    string title = Lang.T("Err_AdminTitle", "Privilege denied");

                    MessageBox.Show(msg, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                Application.Run(new Form1());
            }
        }
    }
}