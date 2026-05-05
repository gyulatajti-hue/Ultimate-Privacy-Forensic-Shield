using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace Telemetry
{
    public static class SystemUtils
    {
        // Rendszergazda jogkör ellenőrzése
        public static bool IsAdministrator()
        {
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

        // Újraindítás Rendszergazdaként
        // Újraindítás Rendszergazdaként
        public static void RestartAsAdmin()
        {
            ProcessStartInfo proc = new ProcessStartInfo
            {
                UseShellExecute = true,
                WorkingDirectory = Environment.CurrentDirectory,
                FileName = Application.ExecutablePath,
                Verb = "runas"
            };

            try
            {
                Process.Start(proc);
            }
            catch { }

            Environment.Exit(0);
        }

        // Fájlok és Mappák törlése
        // Fájlok és Mappák törlése (Okos, rekurzív módszer, ami átugorja a zárolt fájlokat)
        public static void ClearDirectory(string path, string searchPattern = "*")
        {
            if (!Directory.Exists(path)) return;

            // Fájlok törlése az aktuális mappában
            foreach (var file in Directory.GetFiles(path, searchPattern))
            {
                try
                {
                    File.SetAttributes(file, FileAttributes.Normal); // Írásvédett fájlok feloldása
                    File.Delete(file);
                }
                catch { } // Ha zárolva van, csendben átugorjuk
            }

            // Ha mindent törlünk, akkor mappánként rekurzívan megyünk lefelé
            if (searchPattern == "*")
            {
                foreach (var dir in Directory.GetDirectories(path))
                {
                    try
                    {
                        ClearDirectory(dir, searchPattern); // Rekurzív hívás a belső fájlokra
                        Directory.Delete(dir, false); // Végül a kiürített mappa törlése
                    }
                    catch { } // Ha maradt benne zárolt fájl, a mappa is megmarad
                }
            }
        }

        // Registry kulcsok mélyszintű törlése
        public static void ClearRegistryKey(string hive, string path)
        {
            try
            {
                RegistryKey baseKey = hive == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine;
                using (var key = baseKey.OpenSubKey(path, true))
                {
                    if (key != null)
                    {
                        foreach (var sub in key.GetSubKeyNames()) { try { key.DeleteSubKeyTree(sub); } catch { } }
                        foreach (var val in key.GetValueNames()) { try { key.DeleteValue(val); } catch { } }
                    }
                }
            }
            catch { }
        }

        // Registry állapot lekérdezése (Biztonságos)
        public static int CheckRegistry(string path, string key, int blockedValue)
        {
            try
            {
                var val = Registry.GetValue(path, key, null);
                if (val == null) return 0;
                return Convert.ToInt32(val) == blockedValue ? 1 : 0;
            }
            catch { return -1; }
        }

        // Registry módosítása
        public static void SetRegistry(string path, string key, int value)
        {
            try { Registry.SetValue(path, key, value, RegistryValueKind.DWord); } catch { }
        }

        // Háttérfolyamatok futtatása
        public static void RunProcess(string filename, string args, int timeoutMs = 60000)
        {
            try
            {
                using (Process p = new Process())
                {
                    p.StartInfo.FileName = filename;
                    p.StartInfo.Arguments = args;
                    p.StartInfo.WindowStyle = ProcessWindowStyle.Hidden;
                    p.StartInfo.CreateNoWindow = true;

                    // Kimenetek átirányítása a buffer túlcsordulás (deadlock) elkerülése végett
                    p.StartInfo.RedirectStandardOutput = true;
                    p.StartInfo.RedirectStandardError = true;

                    // ÚJ/JAVÍTOTT: Feliratkozás az eseményekre egy üres utasítással.
                    // Ez kötelező, mielőtt meghívjuk a BeginOutputReadLine-t, különben hibát dobhat!
                    p.OutputDataReceived += (sender, e) => { /* A kimenetet eldobjuk a semmibe */ };
                    p.ErrorDataReceived += (sender, e) => { /* A hibaüzeneteket is eldobjuk */ };

                    p.Start();

                    // Aszinkron buffer ürítés megkezdése
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();

                    // Várakozás a folyamat befejezésére (timeoutMs ideig)
                    p.WaitForExit(timeoutMs);

                    // Ha letelt az időkeret, és a folyamat még mindig fut (beragadt), akkor kilőjük
                    if (!p.HasExited)
                    {
                        p.Kill();
                    }
                }
            }
            catch
            {
                // Bármilyen hiba (pl. nem található fájl) esetén csendben továbbmegyünk
            }
        }

        // Böngészők tisztítása
        public static void CleanBrowsers(bool cleanGeneralData, bool cleanPasswords)
        {
            string[] browsersToKill = { "chrome", "msedge", "brave", "opera", "firefox" };
            foreach (var procName in browsersToKill)
            {
                foreach (var proc in Process.GetProcessesByName(procName)) { try { proc.Kill(); } catch { } }
            }
            Thread.Sleep(1000);

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roamingAppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            string[] chromiumPaths = {
                Path.Combine(localAppData, @"Google\Chrome\User Data"),
                Path.Combine(localAppData, @"Microsoft\Edge\User Data"),
                Path.Combine(localAppData, @"BraveSoftware\Brave-Browser\User Data"),
                Path.Combine(roamingAppData, @"Opera Software\Opera Stable")
            };

            var cFiles = new System.Collections.Generic.List<string>();
            var cDirs = new System.Collections.Generic.List<string>();

            if (cleanGeneralData)
            {
                cFiles.AddRange(new[] { "History", "Cookies", @"Network\Cookies", "Web Data" });
                cDirs.AddRange(new[] { "Cache", "Code Cache", "GPUCache", "Default\\Cache" });
            }
            if (cleanPasswords) cFiles.AddRange(new[] { "Login Data" });

            foreach (var basePath in chromiumPaths)
            {
                if (!Directory.Exists(basePath)) continue;
                if (basePath.Contains("Opera")) { CleanBrowserProfile(basePath, cFiles, cDirs); continue; }

                foreach (var dir in Directory.GetDirectories(basePath))
                {
                    string dirName = new DirectoryInfo(dir).Name;
                    if (dirName == "Default" || dirName.StartsWith("Profile")) CleanBrowserProfile(dir, cFiles, cDirs);
                }
            }
        }

        private static void CleanBrowserProfile(string profilePath, System.Collections.Generic.List<string> targetFiles, System.Collections.Generic.List<string> targetDirs)
        {
            foreach (var file in targetFiles)
            {
                try
                {
                    string fp = Path.Combine(profilePath, file);
                    if (File.Exists(fp))
                    {
                        // 1. Megpróbáljuk az Okos SQLite Porszívózást (Vacuum)
                        bool smartCleaned = PerformSmartSqliteCleanup(fp, file);

                        // 2. Védőháló: Ha nem SQLite fájl, vagy zárolás miatt hibára futott, alkalmazzuk a hagyományos végleges törlést
                        if (!smartCleaned)
                        {
                            File.Delete(fp);
                        }
                    }
                }
                catch { }
            }

            foreach (var dir in targetDirs)
            {
                ClearDirectory(Path.Combine(profilePath, dir));
            }
        }

        // ÚJ: Intelligens SQLite adatbázis tisztító (Vacuum)
        private static bool PerformSmartSqliteCleanup(string dbPath, string fileName)
        {
            string[] queries = null;
            string lowerName = fileName.ToLower();

            // A törlendő táblák pontos meghatározása a Chromium architektúra alapján
            if (lowerName.Contains("history"))
            {
                queries = new[] { "DELETE FROM urls;", "DELETE FROM visits;", "DELETE FROM visit_source;", "DELETE FROM keyword_search_terms;", "VACUUM;" };
            }
            else if (lowerName.Contains("web data"))
            {
                queries = new[] { "DELETE FROM autofill;", "DELETE FROM autofill_profiles;", "DELETE FROM credit_cards;", "VACUUM;" };
            }
            else if (lowerName.Contains("cookies"))
            {
                queries = new[] { "DELETE FROM cookies;", "VACUUM;" };
            }
            else if (lowerName.Contains("login data"))
            {
                queries = new[] { "DELETE FROM logins;", "VACUUM;" };
            }

            // Ha nem a fenti fájlok valamelyike, adjunk vissza false-t, hogy simán letörlődjön
            if (queries == null) return false;

            try
            {
                // Csatlakozás közvetlenül a helyi adatbázisfájlhoz
                using (var conn = new SqliteConnection($"Data Source={dbPath}"))
                {
                    conn.Open();
                    foreach (string q in queries)
                    {
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = q;
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                return true; // Sikeres okos törlés és felülírás!
            }
            catch
            {
                // Ha a fájl megsérült vagy egy másik process mégis keményen zárolja, false-t adunk vissza
                return false;
            }
        }


        // Katonai fájlmegsemmisítő logikája (DoD 5220.22-M)
        public static void SecureDeleteDirectory(string targetDir)
        {
            try
            {
                string[] files = Directory.GetFiles(targetDir, "*", SearchOption.AllDirectories);
                foreach (string file in files) { SecureOverwrite(file); File.Delete(file); }
                Directory.Delete(targetDir, true);
            }
            catch { }
        }

        private static void SecureOverwrite(string filepath)
        {
            try
            {
                FileInfo fi = new FileInfo(filepath);
                if (!fi.Exists) return;
                long length = fi.Length;
                fi.IsReadOnly = false;

                using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Write, FileShare.None))
                {
                    byte[] zeros = new byte[4096]; byte[] ones = new byte[4096];
                    for (int i = 0; i < 4096; i++) ones[i] = 255;

                    fs.Position = 0;
                    for (long i = 0; i < length; i += 4096) fs.Write(zeros, 0, (int)Math.Min(4096, length - i));
                    fs.Flush();

                    fs.Position = 0;
                    for (long i = 0; i < length; i += 4096) fs.Write(ones, 0, (int)Math.Min(4096, length - i));
                    fs.Flush();

                    using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                    {
                        byte[] randomBytes = new byte[4096];
                        fs.Position = 0;
                        for (long i = 0; i < length; i += 4096)
                        {
                            rng.GetBytes(randomBytes);
                            fs.Write(randomBytes, 0, (int)Math.Min(4096, length - i));
                        }
                        fs.Flush();
                    }
                }
            }
            catch { }
        }

        // Host fájl kezelése
        // Bővített Host fájl kezelése (Rendszerszintű AdBlock és Tracker blokkoló)
        public static int CheckHosts()
        {
            try
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                if (!File.Exists(p)) return 0;
                string content = File.ReadAllText(p);
                // Ellenőrizzük, hogy a MS és pl. a Google Analytics is blokkolva van-e
                return content.Contains("vortex.data.microsoft.com") && content.Contains("google-analytics.com") ? 1 : 0;
            }
            catch { return -1; }
        }

        public static void ApplyHostsTweaks(bool block)
        {
            try
            {
                // Kibővített tiltólista (Microsoft, Google, Facebook trackerek, analitikák)
                string[] domains = {
                    "vortex.data.microsoft.com", "settings-win.data.microsoft.com", "telecommand.telemetry.microsoft.com",
                    "google-analytics.com", "www.google-analytics.com", "ssl.google-analytics.com", "adservice.google.com",
                    "connect.facebook.net", "graph.facebook.com", "pixel.facebook.com",
                    "appboy.com", "appsflyer.com", "flurry.com", "mixpanel.com", "scorecardresearch.com",
                    "doubleclick.net", "stats.g.doubleclick.net", "syndication.twitter.com"
                };
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                if (!File.Exists(path)) File.Create(path).Close();
                var lines = File.ReadAllLines(path).Where(l => !domains.Any(d => l.Contains(d)) && !l.Contains("# WinPrivacy")).ToList();

                if (block)
                {
                    lines.Add("\n# WinPrivacy Block Start");
                    foreach (var d in domains) lines.Add($"0.0.0.0 {d}");
                    lines.Add("# WinPrivacy Block End");
                }
                File.WriteAllLines(path, lines);
            }
            catch { }
        }


        // Szolgáltatások (Services) ellenőrzése
        public static int CheckServicesStatus()
        {
            return CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\DiagTrack", "Start", 4);
        }

        public static void ApplyServiceTweaks(bool disable)
        {
            string[] services = { "DiagTrack", "dmwappushsvc", "WerSvc" };
            foreach (var svc in services)
            {
                try
                {
                    if (disable) RunProcess("cmd.exe", $"/c net stop {svc} /y");
                    RunProcess("sc", $"config {svc} start= {(disable ? "disabled" : "auto")}");
                }
                catch { }
            }
        }

        // Forensic Szkenner (Audit) motor
        // UTÁNA: Biztonságos rekurzív kereső, ami nem omlik össze a zárolt mappáktól
        public static Tuple<int, long> ScanDirectory(string path, string pattern = "*", bool recursive = false)
        {
            int count = 0; long size = 0;
            if (!Directory.Exists(path)) return new Tuple<int, long>(0, 0);

            try
            {
                // 1. Fájlok beolvasása a jelenlegi (legfelső) mappában
                string[] files = Directory.GetFiles(path, pattern, SearchOption.TopDirectoryOnly);
                count += files.Length;
                foreach (string file in files) { try { size += new FileInfo(file).Length; } catch { } }

                // 2. Ha rekurzív, bemegyünk az almappákba
                if (recursive)
                {
                    string[] dirs = Directory.GetDirectories(path);
                    foreach (string dir in dirs)
                    {
                        try
                        {
                            // Rekurzív hívás önmagára
                            var subResult = ScanDirectory(dir, pattern, true);
                            count += subResult.Item1;
                            size += subResult.Item2;
                        }
                        catch { } // Ha egy konkrét almappához nincs jogunk, azt csendben átugorjuk!
                    }
                }
            }
            catch { } // Védőháló a főkönyvtár olvasási hibái ellen

            return new Tuple<int, long>(count, size);
        }

        public static string BytesToMB(long bytes)
        {
            return (bytes / 1024f / 1024f).ToString("0.00");
        }

        // ÚJ: Registry bizonyítékok (kulcsok és értékek) megszámlálása
        public static int CountRegistryEntries(string hive, string path)
        {
            try
            {
                RegistryKey baseKey = hive == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine;
                using (var key = baseKey.OpenSubKey(path, false)) // Csak olvasás (false)
                {
                    if (key != null)
                    {
                        // Összeadjuk az almappák és az értékek számát
                        return key.GetSubKeyNames().Length + key.GetValueNames().Length;
                    }
                }
            }
            catch { }
            return 0;
        }


        // ÚJ: Watchdog (Őrkutya) regisztrálása a Feladatütemezőbe
        // ÚJ: Watchdog (Őrkutya) regisztrálása (Kettős védelem: Indításkor + 6 Óránként)
        public static bool RegisterWatchdog()
        {
            try
            {
                string exePath = Application.ExecutablePath;

                // 1. Pajzs: Bejelentkezéskor azonnal lefut
                string argsLogon = $"/create /tn \"OmniGhost_Watchdog_Logon\" /tr \"\\\"{exePath}\\\" /silent\" /sc onlogon /rl highest /f";
                RunProcess("schtasks.exe", argsLogon);

                // 2. Pajzs: 6 óránként ismétlődő ellenőrzés (24/7-ben futó gépekhez)
                string argsTimer = $"/create /tn \"OmniGhost_Watchdog_Timer\" /tr \"\\\"{exePath}\\\" /silent\" /sc HOURLY /mo 6 /rl highest /f";
                RunProcess("schtasks.exe", argsTimer);

                return true;
            }
            catch { return false; }
        }

        // ÚJ: Mindkét Watchdog feladat eltávolítása a Feladatütemezőből
        public static bool UnregisterWatchdog()
        {
            try
            {
                RunProcess("schtasks.exe", "/delete /tn \"OmniGhost_Watchdog_Logon\" /f");
                RunProcess("schtasks.exe", "/delete /tn \"OmniGhost_Watchdog_Timer\" /f");
                return true;
            }
            catch { return false; }
        }

        

        // ÚJ: Ellenőrzi, hogy létezik-e a tűzfalszabályunk
        public static int CheckFirewallRule(string ruleName)
        {
            try
            {
                using (Process p = new Process())
                {
                    p.StartInfo.FileName = "netsh";
                    p.StartInfo.Arguments = $"advfirewall firewall show rule name=\"{ruleName}\"";
                    p.StartInfo.UseShellExecute = false;
                    p.StartInfo.RedirectStandardOutput = true;
                    p.StartInfo.CreateNoWindow = true;
                    p.Start();
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(3000); // Max 3 másodpercet várunk

                    // Ha a kimenetben szerepel a nevünk, akkor a szabály aktív (1 = TILTVA)
                    return output.Contains(ruleName) ? 1 : 0;
                }
            }
            catch { return 0; }
        }

        // ÚJ: Ellenőrzi a Feladatütemező (Task Scheduler) állapotát PowerShell-lel
        // Azért kell PS-t használni, mert az minden nyelven (magyar, angol) "Disabled"-et ad vissza, nem "Letiltva"-t.
        public static int CheckTaskDisabled(string taskPath, string taskName)
        {
            try
            {
                using (Process p = new Process())
                {
                    p.StartInfo.FileName = "powershell.exe";
                    p.StartInfo.Arguments = $"-NoProfile -Command \"(Get-ScheduledTask -TaskPath '{taskPath}' -TaskName '{taskName}' -ErrorAction SilentlyContinue).State\"";
                    p.StartInfo.UseShellExecute = false;
                    p.StartInfo.RedirectStandardOutput = true;
                    p.StartInfo.CreateNoWindow = true;
                    p.Start();
                    string output = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(3000);

                    // Ha az állapot Disabled, akkor a tiltás sikeres volt (1)
                    return output.Equals("Disabled", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                }
            }
            catch { return 0; }
        }


        // ÚJ: SSD felismerő biztonsági metódus
        public static bool IsDriveSSD(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path)) return false;
                // Kinyerjük a meghajtó betűjelét (pl. "C:\Valami" -> "C")
                string driveLetter = Path.GetPathRoot(path)?.Substring(0, 1);
                if (string.IsNullOrEmpty(driveLetter)) return false;

                using (Process p = new Process())
                {
                    p.StartInfo.FileName = "powershell.exe";
                    // PowerShell parancs a pontos fizikai média típus lekérésére a partíció betűjele alapján
                    p.StartInfo.Arguments = $"-NoProfile -Command \"(Get-Partition -DriveLetter {driveLetter} | Get-Disk | Get-PhysicalDisk).MediaType\"";
                    p.StartInfo.UseShellExecute = false;
                    p.StartInfo.RedirectStandardOutput = true;
                    p.StartInfo.CreateNoWindow = true;
                    p.Start();
                    string output = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(3000);

                    // Ha a kimenet SSD, true-val térünk vissza
                    return output.Equals("SSD", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; } // Ha hiba van, inkább engedjük tovább (vagy egyedi hibaág is lehetne)
        }


        // ÚJ: NetBIOS over TCP/IP ellenőrzése (Láthatatlanság)
        public static int CheckNetBIOS()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\NetBT\Parameters\Interfaces"))
                {
                    if (key == null) return 0;
                    foreach (var sub in key.GetSubKeyNames())
                    {
                        using (var intKey = key.OpenSubKey(sub))
                        {
                            var val = intKey?.GetValue("NetbiosOptions");
                            // 2 = Disabled. Ha bármelyik kártyán nincs letiltva, akkor 0-t adunk vissza.
                            if (val != null && Convert.ToInt32(val) != 2) return 0;
                        }
                    }
                    return 1; // Teljesen védett
                }
            }
            catch { return -1; }
        }

        // ÚJ: NetBIOS over TCP/IP letiltása/engedélyezése
        public static void DisableNetBIOS(bool disable)
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\NetBT\Parameters\Interfaces", true))
                {
                    if (key == null) return;
                    foreach (var sub in key.GetSubKeyNames())
                    {
                        using (var intKey = key.OpenSubKey(sub, true))
                        {
                            // 2 = Disable, 0 = Default (DHCP)
                            intKey?.SetValue("NetbiosOptions", disable ? 2 : 0, RegistryValueKind.DWord);
                        }
                    }
                }
            }
            catch { }
        }

        // ÚJ: Hardver Driver Telemetria (NVIDIA, AMD, Intel) ellenőrzése
        public static int CheckDriverTelemetry()
        {
            string[] services = { "NvTelemetryContainer", "AmdCrashDefender", "SurSvc" };
            int foundCount = 0;
            int disabledCount = 0;

            foreach (var svc in services)
            {
                try
                {
                    // Közvetlenül nézzük meg, hogy egyáltalán létezik-e a szolgáltatás
                    using (var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{svc}"))
                    {
                        if (key != null)
                        {
                            foundCount++;
                            var val = key.GetValue("Start");
                            // Ha létezik, és az értéke 4 (Letiltva)
                            if (val != null && Convert.ToInt32(val) == 4)
                            {
                                disabledCount++;
                            }
                        }
                    }
                }
                catch { }
            }

            // JAVÍTÁS: Ha egyetlen kém-szolgáltatás sincs telepítve a gépre, 
            // akkor az eleve védett ("TILTVA") állapotot jelent!
            if (foundCount == 0) return 1;

            return (disabledCount == foundCount) ? 1 : 0;
        }

        // ÚJ: Hardver Driver Telemetria letiltása/engedélyezése
        public static void DisableDriverTelemetry(bool disable)
        {
            string[] services = { "NvTelemetryContainer", "AmdCrashDefender", "SurSvc" };
            foreach (var svc in services)
            {
                try
                {
                    if (disable) RunProcess("cmd.exe", $"/c net stop {svc} /y");
                    RunProcess("sc", $"config {svc} start= {(disable ? "disabled" : "auto")}");
                }
                catch { }
            }
        }

        // ÚJ: Visszaállítási pontok listájának lekérése PowerShell-lel
        public static string GetRestorePoints()
        {
            try
            {
                using (Process p = new Process())
                {
                    p.StartInfo.FileName = "powershell.exe";
                    p.StartInfo.Arguments = "-NoProfile -Command \"Get-ComputerRestorePoint | Select-Object SequenceNumber, Description, @{Name='Date';Expression={$_.CreationTime}} | Format-Table -AutoSize | Out-String\"";
                    p.StartInfo.UseShellExecute = false;
                    p.StartInfo.RedirectStandardOutput = true;
                    p.StartInfo.CreateNoWindow = true;
                    p.Start();
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(5000);
                    return string.IsNullOrWhiteSpace(output) ? "Nem található mentett visszaállítási pont." : output;
                }
            }
            catch { return "Hiba a visszaállítási pontok lekérése közben."; }
        }

        // ÚJ: A Windows gyári helyreállító felületének (rstrui.exe) elindítása
        public static void LaunchSystemRestore()
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = "rstrui.exe", UseShellExecute = true });
            }
            catch { MessageBox.Show("Nem sikerült elindítani a rendszer-visszaállítást.", "Hiba", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }


        // ÚJ: DNS over HTTPS (DoH) állapotának ellenőrzése
        public static int CheckDoH()
        {
            return CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Dnscache\Parameters", "EnableAutoDoh", 2);
        }

        // ÚJ: DNS over HTTPS (DoH) bekapcsolása (Titkosítás)
        public static void ApplyDoH(bool disable)
        {
            // A Windows 11-ben a 2-es érték kötelezővé teszi a titkosítást, a 0 kikapcsolja.
            SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Dnscache\Parameters", "EnableAutoDoh", disable ? 2 : 0);
        }

        // ÚJ: MFT Last Access Time ellenőrzése
        public static int CheckLastAccess()
        {
            try
            {
                var val = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", null);
                if (val == null) return 0;

                long v = Convert.ToInt64(val);
                // Windows 10/11-ben a 0x80000000 bites maszk is lehet aktív.
                // Az 1 (User disabled) és 3 (System disabled), illetve maszkolt verzióik jelentik a tiltást.
                return (v == 1 || v == 3 || (v & 1) == 1) ? 1 : 0;
            }
            catch { return -1; }
        }

        // ÚJ: MFT Last Access Time letiltása (Lopakodó fájlrendszer)
        public static void ApplyLastAccess(bool disable)
        {
            try
            {
                // Az fsutil parancs futtatása
                RunProcess("fsutil", "behavior set disablelastaccess " + (disable ? "1" : "0"));
                // A Registry azonnali, kényszerített módosítása is, hogy a felület azonnal frissüljön
                SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", disable ? 1 : 0);
            }
            catch { }
        }



        // ÚJ: Hardveres Kamera Kill-Switch (Eszközkezelő szinten)
        // JAVÍTÁS: Eszközök letiltása biztonságos szintaktikával és kötelező várakozással
        public static void ToggleCamera(bool disable)
        {
            SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsAccessCamera", disable ? 2 : 0);
            string action = disable ? "Disable-PnpDevice -Confirm:$false" : "Enable-PnpDevice -Confirm:$false";

            RunProcess("powershell.exe", $"-NoProfile -Command \"Get-PnpDevice -Class 'Camera','Image' -ErrorAction SilentlyContinue | {action}\"", 120000);

            // KÖTELEZŐ: Várunk 1.5 másodpercet, hogy az Eszközkezelő (PnP Manager) adatbázisa frissüljön!
            Thread.Sleep(1500);
        }

        public static void ToggleMicrophone(bool disable)
        {
            SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsAccessMicrophone", disable ? 2 : 0);
            string action = disable ? "Disable-PnpDevice -Confirm:$false" : "Enable-PnpDevice -Confirm:$false";

            RunProcess("powershell.exe", $"-NoProfile -Command \"Get-PnpDevice -Class 'AudioEndpoint' -ErrorAction SilentlyContinue | Where-Object {{$_.FriendlyName -match 'Microphone|Mikrofon|Mic'}} | {action}\"", 120000);

            Thread.Sleep(1500);
        }

        public static void ToggleBluetooth(bool disable)
        {
            string action = disable ? "Disable-PnpDevice -Confirm:$false" : "Enable-PnpDevice -Confirm:$false";

            RunProcess("powershell.exe", $"-NoProfile -Command \"Get-PnpDevice -Class 'Bluetooth' -ErrorAction SilentlyContinue | {action}\"", 120000);

            Thread.Sleep(1500);
        }

        // ÚJ: Windows Update Erőszakos Blokkoló
        public static void ToggleWindowsUpdate(bool disable)
        {
            if (disable)
            {
                RunProcess("cmd.exe", "/c net stop wuauserv /y");
                RunProcess("cmd.exe", "/c net stop UsoSvc /y");
                RunProcess("sc", "config wuauserv start= disabled");
                RunProcess("sc", "config UsoSvc start= disabled");
                SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate", 1);
            }
            else
            {
                RunProcess("sc", "config wuauserv start= demand");
                RunProcess("sc", "config UsoSvc start= demand");
                SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate", 0);
                RunProcess("cmd.exe", "/c net start wuauserv");
                RunProcess("cmd.exe", "/c net start UsoSvc");
            }
        }

        // ÚJ: Windows Defender Teljes Blokkolása / Engedélyezése
        public static void ToggleDefender(bool disable)
        {
            try
            {
                if (disable)
                {
                    // Registry kulcsok (A Manipulációvédelem kikapcsolása után lépnek életbe)
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender", "DisableAntiSpyware", 1);
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection", "DisableRealtimeMonitoring", 1);
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection", "DisableBehaviorMonitoring", 1);
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection", "DisableOnAccessProtection", 1);
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection", "DisableScanOnRealtimeEnable", 1);

                    // PowerShell parancsok a valós idejű védelem lekapcsolására a háttérben
                    RunProcess("powershell.exe", "-NoProfile -Command \"Set-MpPreference -DisableRealtimeMonitoring $true -ErrorAction SilentlyContinue\"", 10000);
                    RunProcess("powershell.exe", "-NoProfile -Command \"Set-MpPreference -DisableBehaviorMonitoring $true -ErrorAction SilentlyContinue\"", 10000);
                }
                else
                {
                    // Visszaállítás Gyári állapotra
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender", "DisableAntiSpyware", 0);
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection", "DisableRealtimeMonitoring", 0);
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection", "DisableBehaviorMonitoring", 0);
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection", "DisableOnAccessProtection", 0);
                    SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection", "DisableScanOnRealtimeEnable", 0);

                    RunProcess("powershell.exe", "-NoProfile -Command \"Set-MpPreference -DisableRealtimeMonitoring $false -ErrorAction SilentlyContinue\"", 10000);
                    RunProcess("powershell.exe", "-NoProfile -Command \"Set-MpPreference -DisableBehaviorMonitoring $false -ErrorAction SilentlyContinue\"", 10000);
                }
            }
            catch { }
        }


        // ÚJ: Telemetria EXE fájlok tűzfal-szabályának ellenőrzése
        public static int CheckExeFirewallRules()
        {
            // Elegendő csak az egyik fő szabály meglétét vizsgálni
            return CheckFirewallRule("WinPrivacy_ExeBlock_CompatTelRunner");
        }

        // ÚJ: Telemetria EXE fájlok kimenő forgalmának blokkolása a Tűzfalban
        public static void ToggleExeFirewallRules(bool disable)
        {
            // A legagresszívebb Windows adatgyűjtő programok listája
            string[] telemetryExes = {
                @"%WINDIR%\System32\CompatTelRunner.exe",
                @"%WINDIR%\System32\DeviceCensus.exe",
                @"%WINDIR%\System32\wsqmcons.exe",
                @"%WINDIR%\System32\appraiser.exe",
                @"%WINDIR%\System32\diagtrackrunner.exe"
            };

            foreach (var exe in telemetryExes)
            {
                try
                {
                    // A fájlnév kinyerése a szabály nevéhez (pl. "CompatTelRunner")
                    string exeName = Path.GetFileNameWithoutExtension(exe.Replace("%WINDIR%", "C:\\Windows"));
                    string ruleName = $"WinPrivacy_ExeBlock_{exeName}";

                    // Először mindenképp töröljük a meglévőt, hogy ne duplikálódjon
                    RunProcess("netsh", $"advfirewall firewall delete rule name=\"{ruleName}\"");

                    if (disable)
                    {
                        // Ha blokkolunk, létrehozunk egy szigorú kimenő (out) tiltást (block) a programra
                        RunProcess("netsh", $"advfirewall firewall add rule name=\"{ruleName}\" dir=out action=block program=\"{exe}\" enable=yes");
                    }
                }
                catch { }
            }
        }

        // ÚJ: USB Adathordozók (Pendrive/Külső HDD) Blokkolása (Az egér/billentyűzet működik tovább!)
        public static void ToggleUSBStorage(bool disable)
        {
            try
            {
                // A Start érték 4 = Letiltva, 3 = Kézi/Automatikus indítás
                SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\USBSTOR", "Start", disable ? 4 : 3);
            }
            catch { }
        }

      

        // ÚJ: Távoli Asztal (RDP) és Távsegítség Teljes Blokkolása
        public static void ToggleRDP(bool disable)
        {
            try
            {
                // Registry szintű tiltás
                SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections", disable ? 1 : 0);
                SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Terminal Server", "AllowTSConnections", disable ? 0 : 1);

                // Tűzfal szintű tiltás a teljes RDP csoportra
                string enableRule = disable ? "No" : "Yes";
                RunProcess("netsh", $"advfirewall firewall set rule group=\"remote desktop\" new enable={enableRule}");
            }
            catch { }
        }

        // ÚJ: Intelligens Szabadhely-törlő (SSD/HDD felismeréssel)
        // ÚJ: Intelligens Szabadhely-törlő (Kiegészítve a Slack Space pipával)
        public static void IntelligentFreeSpaceWipe(string drivePath, bool forceSlackSpaceWipe)
        {
            try
            {
                string driveLetter = Path.GetPathRoot(drivePath)?.Substring(0, 1);
                if (string.IsNullOrEmpty(driveLetter)) return;

                // Ha SSD ÉS nincs bepipálva a Slack Space erőszakos törlése
                if (IsDriveSSD(drivePath) && !forceSlackSpaceWipe)
                {
                    // SSD ESETÉN: Hardveres ReTrim küldése (Gyors, kíméli a lemezt)
                    RunProcess("powershell.exe", $"-NoProfile -Command \"Optimize-Volume -DriveLetter {driveLetter} -ReTrim -Verbose\"", 300000);
                }
                else
                {
                    // HDD ESETÉN, VAGY HA BE LETT PIPÁLVA A SLACK SPACE: 
                    // Hagyományos katonai felülírás (Cipher). Extrém lassú, de a szektorok végét is felülírja!
                    RunProcess("cipher.exe", $"/w:{driveLetter}:\\", 86400000);
                }
            }
            catch { }
        }

        // JAVÍTÁS: Golyóálló hardver állapot lekérdezés (Beépített PowerShell logikával)
        public static bool GetPnpDeviceDisabled(string pnpClass, string nameFilter = "")
        {
            try
            {
                using (Process p = new Process())
                {
                    // A class neveket aposztrófokba csomagoljuk a PowerShell számára (pl. 'Camera','Image')
                    string formattedClass = string.Join(",", pnpClass.Split(',').Select(c => $"'{c.Trim()}'"));
                    string filter = string.IsNullOrEmpty(nameFilter) ? "" : $"| Where-Object {{$_.FriendlyName -match '{nameFilter}'}}";

                    // Intelligens PS szkript: Visszaadja a "True"-t, ha VAN legalább egy eszköz, ami 22-es (Disabled) vagy Error státuszú
                    string psCommand = $"$devs = Get-PnpDevice -Class {formattedClass} -ErrorAction SilentlyContinue {filter}; if ($devs) {{ if (($devs.ConfigManagerErrorCode -contains 22) -or ($devs.Status -match 'Error|Disabled')) {{ Write-Output 'True' }} else {{ Write-Output 'False' }} }} else {{ Write-Output 'False' }}";

                    p.StartInfo.FileName = "powershell.exe";
                    p.StartInfo.Arguments = $"-NoProfile -Command \"{psCommand}\"";
                    p.StartInfo.UseShellExecute = false;
                    p.StartInfo.RedirectStandardOutput = true;
                    p.StartInfo.CreateNoWindow = true;
                    p.Start();

                    string output = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(5000);

                    return output.Equals("True", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }

        // ÚJ: Szolgáltatás állapotának lekérése (Update, RDP, Defender)
        public static bool GetServiceDisabled(string serviceName)
        {
            try
            {
                using (Process p = new Process())
                {
                    p.StartInfo.FileName = "powershell.exe";
                    p.StartInfo.Arguments = $"-NoProfile -Command \"(Get-Service -Name '{serviceName}' -ErrorAction SilentlyContinue).StartType\"";
                    p.StartInfo.UseShellExecute = false;
                    p.StartInfo.RedirectStandardOutput = true;
                    p.StartInfo.CreateNoWindow = true;
                    p.Start();
                    string output = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(5000);
                    return output.Equals("Disabled", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }


        // --- ÚJ: EXTRÉM FORENSIC MFT TISZTÍTÓ (BleachBit trükk) ---
        public static void WipeMFTRecords()
        {
            try
            {
                // Egy rejtett ideiglenes mappa létrehozása a C: gyökerében, hogy ne ütközzünk útvonalhossz-korlátokba
                string tempDir = @"C:\OmniGhost_MFT_Wipe_" + Guid.NewGuid().ToString().Substring(0, 8);
                Directory.CreateDirectory(tempDir);

                // Ciklus: Létrehozunk 50,000 darab 0 bájtos fájlt, amiknek a neve egy dupla GUID (nagyon hosszú random szöveg).
                // Ez az NTFS fájlrendszert arra kényszeríti, hogy újrahasznosítsa az MFT (Master File Table) összes szabad rekordját,
                // így felülírva a hetekkel ezelőtt letörölt fájljaid (pl. szerzodes.pdf) neveit!
                for (int i = 0; i < 50000; i++)
                {
                    string randomLongName = Guid.NewGuid().ToString().Replace("-", "") + Guid.NewGuid().ToString().Replace("-", "") + ".tmp";
                    string filePath = Path.Combine(tempDir, randomLongName);

                    using (FileStream fs = File.Create(filePath))
                    {
                        // Csak létrehozzuk és azonnal be is zárjuk. 0 bájt.
                    }
                }

                // Amikor kész, nyom nélkül letöröljük az egészet. A régi MFT nevek már felül lettek írva a random GUID-okkal.
                ClearDirectory(tempDir);
                Directory.Delete(tempDir, true);
            }
            catch { }
        }


         // --- BÖNGÉSZŐ RENDSZERGAZDA JOG MEGVONÁSA (RunAsInvoker) ---
        public static void ToggleBrowserAdminRights(bool revoke)
        {
            string[] browsers = { "chrome.exe", "msedge.exe", "firefox.exe", "brave.exe", "opera.exe", "vivaldi.exe", "waterfox.exe", "palemoon.exe", "thorium.exe", "librewolf.exe" };

            string[] searchPaths = {
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar")
            };

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            dynamic shell = Activator.CreateInstance(shellType);

            foreach (string path in searchPaths)
            {
                if (!Directory.Exists(path)) continue;
                string[] lnkFiles = Directory.GetFiles(path, "*.lnk", SearchOption.AllDirectories);

                foreach (string lnk in lnkFiles)
                {
                    try
                    {
                        dynamic shortcut = shell.CreateShortcut(lnk);
                        string target = shortcut.TargetPath;
                        if (string.IsNullOrEmpty(target)) continue;

                        string args = shortcut.Arguments ?? "";
                        string desc = shortcut.Description ?? "";

                        if (revoke)
                        {
                            bool isBrowser = false;
                            foreach (string b in browsers)
                            {
                                if (target.EndsWith(b, StringComparison.OrdinalIgnoreCase)) { isBrowser = true; break; }
                            }

                            if (isBrowser)
                            {
                                shortcut.Description = $"SAFE_BROWSER_BACKUP|||{target}|||{args}";
                                shortcut.TargetPath = "cmd.exe";
                                // JAVÍTÁS: A RunAsInvoker környezeti változót használjuk, amely elveszi a rendszergazda jogot, de nem töri el a Chromium homokozóját!
                                shortcut.Arguments = $"/c set __COMPAT_LAYER=RunAsInvoker && start \"\" \"{target}\" {args}";
                                shortcut.IconLocation = $"{target},0";
                                shortcut.WindowStyle = 7;
                                shortcut.Save();
                            }
                        }
                        else
                        {
                            if (target.EndsWith("cmd.exe", StringComparison.OrdinalIgnoreCase) && desc.StartsWith("SAFE_BROWSER_BACKUP|||"))
                            {
                                string[] parts = desc.Split(new string[] { "|||" }, StringSplitOptions.None);
                                if (parts.Length >= 2)
                                {
                                    shortcut.TargetPath = parts[1];
                                    shortcut.Arguments = parts.Length > 2 ? parts[2] : "";
                                    shortcut.Description = "";
                                    shortcut.WindowStyle = 1;
                                    shortcut.Save();
                                }
                            }
                        }
                    }
                    catch { }
                }
            }
        }


        // --- DINAMIKUS MAC ÜTEMEZŐ REGISZTRÁLÁSA ---
        public static bool RegisterMacSpooferTask(int minutes)
        {
            try
            {
                string exePath = Application.ExecutablePath;
                // Korábbi feladat törlése, hogy ne legyen ütközés
                RunProcess("schtasks.exe", "/delete /tn \"OmniGhost_MacSpoofer\" /f");

                // Új feladat létrehozása: 
                // /sc MINUTE -> Percalapú ütemezés
                // /mo [minutes] -> Hány percenként
                string args = $"/create /tn \"OmniGhost_MacSpoofer\" /tr \"\\\"{exePath}\\\" /macspoof\" /sc MINUTE /mo {minutes} /rl highest /f";
                RunProcess("schtasks.exe", args);
                return true;
            }
            catch { return false; }
        }

        public static void UnregisterMacSpooferTask()
        {
            RunProcess("schtasks.exe", "/delete /tn \"OmniGhost_MacSpoofer\" /f");
        }



        // --- ÚJ: SEGÉDMETÓDUS SZÖVEGES REGISTRY ÉRTÉKEKHEZ ---
        public static void SetRegistryString(string path, string key, string value)
        {
            try { Microsoft.Win32.Registry.SetValue(path, key, value, Microsoft.Win32.RegistryValueKind.String); } catch { }
        }

        // --- 1. OS UJJLENYOMAT ÁLCÁZÁS (TTL SPOOFING) ---
        public static void SetOSFingerprintTTL(bool stealthLinux)
        {
            // 64 a Linux/Android szabvány, 128 a Windows.
            int ttlValue = stealthLinux ? 64 : 128;
            SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", "DefaultTTL", ttlValue);
            SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DefaultTTL", ttlValue);
        }

        // --- 2. WI-FI RÁDIÓCSEND (PROBE REQUEST NÉMÍTÁS) ---
        public static void SilenceWiFiProfiles()
        {
            string script = "$xml=netsh wlan show profiles | Select-String ':(.+)$' | %{$_.Matches.Groups[1].Value.Trim()}; foreach($p in $xml){ netsh wlan set profileparameter name=\"$p\" connectionMode=manual }";
            RunProcess("powershell.exe", $"-NoProfile -Command \"{script}\"", 30000);
        }

        // ÚJ: WI-FI AUTO-CSATLAKOZÁS VISSZAÁLLÍTÁSA
        public static void RestoreWiFiProfiles()
        {
            string script = "$xml=netsh wlan show profiles | Select-String ':(.+)$' | %{$_.Matches.Groups[1].Value.Trim()}; foreach($p in $xml){ netsh wlan set profileparameter name=\"$p\" connectionMode=auto }";
            RunProcess("powershell.exe", $"-NoProfile -Command \"{script}\"", 30000);
        }

        // --- 3. LAN PÁNCÉL (NYILVÁNOS HÁLÓZAT KÉNYSZERÍTÉS) ---
        public static void EnforcePublicNetwork()
        {
            RunProcess("powershell.exe", "-NoProfile -Command \"Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Public\"", 15000);
        }

        // ÚJ: PRIVÁT HÁLÓZAT VISSZAÁLLÍTÁSA (PÁNCÉL KIKAPCSOLÁSA)
        public static void RestorePrivateNetwork()
        {
            RunProcess("powershell.exe", "-NoProfile -Command \"Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Private\"", 15000);
        }

        // --- 4. GÉPNÉV (HOSTNAME) RANDOMIZÁLÓ ---
        public static string RandomizeHostname()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var random = new Random();
            string newName = "DESKTOP-" + new string(System.Linq.Enumerable.Repeat(chars, 7).Select(s => s[random.Next(s.Length)]).ToArray());

            SetCustomHostname(newName); // Meghívjuk az új közös metódust
            return newName;
        }

        // ÚJ: EGYEDI GÉPNÉV BEÁLLÍTÁSA (VISSZAÁLLÍTÁSHOZ IS)
        public static void SetCustomHostname(string newName)
        {
            // A Windows 4 különböző helyen tárolja a gépnevet, mindet át kell írni!
            SetRegistryString(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\ComputerName\ComputerName", "ComputerName", newName);
            SetRegistryString(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\ComputerName\ActiveComputerName", "ComputerName", newName);
            SetRegistryString(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", "Hostname", newName);
            SetRegistryString(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", "NV Hostname", newName);
        }


        // --- ÉLŐ KAPCSOLATOK GUILLOTINE-JA (SESSION KILL) ---
        public static void ExecuteSessionGuillotine()
        {
            // Megkeresi az összes aktív (Up) hálózati kártyát, és erőszakosan, megerősítés nélkül újraindítja őket.
            // Ez azonnal eldob (Drop/RST) minden élő TCP és UDP munkamenetet.
            RunProcess("powershell.exe", "-NoProfile -Command \"Get-NetAdapter | Where-Object Status -eq 'Up' | Restart-NetAdapter -Confirm:$false\"", 15000);
        }

        // --- SZÖVEGES REGISTRY ÉRTÉK ELLENŐRZÉSE ---
        public static int CheckRegistryString(string path, string key, string expectedValue)
        {
            try
            {
                // Kiolvassuk az értéket a megadott útvonalról
                var val = Microsoft.Win32.Registry.GetValue(path, key, null);
                if (val == null) return 0;

                // Összehasonlítjuk a kiolvasott szöveget az elvárttal (pl. "Deny")
                return val.ToString().Equals(expectedValue, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            }
            catch { return -1; }
        }

    }
}