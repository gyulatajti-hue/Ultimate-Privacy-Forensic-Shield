using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Telemetry
{
    public partial class Form1 : Form
    {
        private List<PrivacyItem> privacyItems;
        private List<CleanupItem> cleanupItems;
        private List<BloatwareItem> bloatwareItems;

        private ListView lvPrivacy;
        private ListView lvCleanup;
        private ListView lvBloatware;
        private Label lblStatus;
        private ProgressBar progressBar;
        private TextBox txtShredPath;
        private Button btnShred;
        private ListBox lstExif;
        private Button btnCamOff, btnMicOff, btnBTOff, btnUsbOff, btnWuOff, btnDefOff, btnRDPOff;
        private int _privacyRefreshGeneration = 0;
        private Button btnStopClean;
        private CancellationTokenSource _cleanupCts;

        public Form1()
        {
            string msg1 = Lang.T("Msg_Welcome",
                "WELCOME TO ULTIMATE PRIVACY & FORENSIC SHIELD V27.1\n\n" +
                "Please follow these rules for error-free operation:\n" +
                "1. CLOSE ALL OTHER PROGRAMS (Browsers, Word, etc.)!\n" +
                "2. CORRECT ORDER: First run an Audit on tab 2 (Cleanup), delete the past, and only then use tab 1 (Privacy) for the future!\n" +
                "3. RESTART REQUIRED after completing the processes!\n\n" +
                "⚠️ IMPORTANT SECURITY WARNINGS:\n\n" +
                "🛡️ ANTIVIRUS ALERTS (False Positives):\nSince the program modifies the deepest processes of Windows, antiviruses may falsely block it as a 'HackTool'. Add it to exclusions if necessary!\n\n" +
                "🔄 WINDOWS IS CONSTANTLY CHANGING:\nUpdates can turn features back on. Use the 'Watchdog' function to maintain protection!");

            string title1 = Lang.T("Title_Welcome", "User Manual (1/2)");

            MessageBox.Show(msg1, title1, MessageBoxButtons.OK, MessageBoxIcon.Information);

            string msg2 = Lang.T("Msg_CorpWarning",
                "🚫 STRICTLY FORBIDDEN TO USE IN CORPORATE ENVIRONMENTS! 🚫\n\n" +
                "This program is designed EXCLUSIVELY for PRIVATE/HOME computers. If you run it on a corporate network or company laptop, you must expect the following serious consequences:\n\n" +
                "🚨 IMMEDIATE IT ALERT: Deleting event logs and hiding traces will be detected by corporate antivirus (EDR/SOC) as a Ransomware attack or breach.\n\n" +
                "💥 NETWORK DISCONNECTION: By blocking NetBIOS and telemetry, your machine will become invisible. You won't reach company shared folders, printers, and internal servers.\n\n" +
                "⚔️ ENDLESS BATTLE WITH THE SERVER: The program will constantly overwrite the company's central Group Policy (GPO), causing fatal system instability.\n\n" +
                "⚠️ ACCOUNTABILITY: Running these features seriously violates corporate IT security policies!\n\n" +
                "Please use it only at your own risk, exclusively on your own device!");

            string title2 = Lang.T("Title_CorpWarning", "CRITICAL WARNING (2/2)");

            MessageBox.Show(msg2, title2, MessageBoxButtons.OK, MessageBoxIcon.Stop);

            InitializeComponent();

            privacyItems = DataRepository.GetPrivacyItems();
            cleanupItems = DataRepository.GetCleanupItems();
            bloatwareItems = DataRepository.GetBloatwareItems();

            SetupUI();
        }

        private void SetupUI()
        {
            this.Text = Lang.T("Main_Title", "Ultimate Privacy & Forensic Shield v27.1");
            this.Size = new Size(1200, 850);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            TabControl tabControl = new TabControl { Top = 10, Left = 10, Width = 1160, Height = 680 };

            // ==========================================================================================================
            // --- 1. FÜL: TILTÁSOK (GHOST MODE) ---
            // ==========================================================================================================
            TabPage tabPrivacy = new TabPage(Lang.T("Tab_Privacy", "🛡️ Privacy (Ghost Mode)"));
            Label lblPrivDesc = new Label
            {
                Text = Lang.T("Desc_Privacy", "💡 GUIDE: This tab prevents future Windows data collection and spying at the system level. Find the features you want to disable (e.g., Telemetry, Camera), then press the red 'BLOCK' button. Settings are made in the Registry. The 'WATCHDOG' buttons automate protection: upon login, the program silently restores blocks if Windows Update turned them back on."),
                Top = 10,
                Left = 10,
                Width = 1130,
                Height = 65,
                ForeColor = Color.DarkBlue,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            CheckBox chkAllPrivacy = new CheckBox { Text = Lang.T("Chk_SelectAll", "☑ Select / Deselect All"), Top = 80, Left = 10, Width = 230, Font = new Font("Segoe UI", 9, FontStyle.Bold) };

            Label lblFilter = new Label { Text = Lang.T("Lbl_Filter", "Filter Category:"), Top = 82, Left = 250, Width = 130, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            ComboBox cmbFilter = new ComboBox { Top = 80, Left = 380, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9) };

            string showAll = Lang.T("Filter_All", "Show All");
            string catSys = Lang.T("Cat_Sys", "👁️ System & Telemetry");
            string catNet = Lang.T("Cat_Net", "🌐 Network & Stealth");
            string catAi = Lang.T("Cat_Ai", "🤖 Artificial Intelligence");
            string catOffice = Lang.T("Cat_Office", "📄 Microsoft Office Shields");
            string catApp = Lang.T("Cat_App", "💻 Browsers & Apps");
            string catHw = Lang.T("Cat_Hw", "⚙️ Hardware & Drivers");

            cmbFilter.Items.AddRange(new string[] { showAll, catSys, catNet, catAi, catOffice, catApp, catHw });
            cmbFilter.SelectedIndex = 0;

            lvPrivacy = new ListView { Top = 115, Left = 10, Width = 1130, Height = 410, View = View.Details, CheckBoxes = true, FullRowSelect = true, GridLines = true };
            lvPrivacy.Columns.Add(Lang.T("Col_Name", "Name"), 280);
            lvPrivacy.Columns.Add(Lang.T("Col_Status", "Status"), 120);
            lvPrivacy.Columns.Add(Lang.T("Col_Desc", "Description"), 1500);

            ListViewGroup grpSys = new ListViewGroup(catSys);
            ListViewGroup grpNet = new ListViewGroup(catNet);
            ListViewGroup grpAi = new ListViewGroup(catAi);
            ListViewGroup grpOffice = new ListViewGroup(catOffice);
            ListViewGroup grpApp = new ListViewGroup(catApp);
            ListViewGroup grpHw = new ListViewGroup(catHw);
            lvPrivacy.Groups.AddRange(new ListViewGroup[] { grpSys, grpNet, grpAi, grpOffice, grpApp, grpHw });

            Func<string, string> GetCategory = (name) => {
                string lower = name.ToLower();
                if (lower.Contains("office") || lower.Contains("excel") || lower.Contains("word") || lower.Contains("outlook")) return catOffice;
                if (lower.Contains("kamera") || lower.Contains("mikrofon") || lower.Contains("driver") || lower.Contains("hardver") || lower.Contains("wpbt") || lower.Contains("biometria") || lower.Contains("hardware") || lower.Contains("camera") || lower.Contains("mic")) return catHw;
                if (lower.Contains("ipv6") || lower.Contains("dns") || lower.Contains("ping") || lower.Contains("wpad") || lower.Contains("mdns") || lower.Contains("upnp") || lower.Contains("mac") || lower.Contains("p2p") || lower.Contains("netbios") || lower.Contains("wifi") || lower.Contains("hálózat") || lower.Contains("network") || lower.Contains("smb")) return catNet;
                if (lower.Contains("ai") || lower.Contains("copilot") || lower.Contains("recall") || lower.Contains("gépelési") || lower.Contains("hangadatok") || lower.Contains("cortana") || lower.Contains("typing") || lower.Contains("voice")) return catAi;
                if (lower.Contains("edge") || lower.Contains("böngésző") || lower.Contains("app") || lower.Contains("skype") || lower.Contains("xbox") || lower.Contains("telefon") || lower.Contains("játék") || lower.Contains("zsaroló") || lower.Contains("browser") || lower.Contains("phone") || lower.Contains("game") || lower.Contains("ransomware")) return catApp;
                return catSys;
            };

            Action PopulatePrivacyList = () => {
                lvPrivacy.Items.Clear();
                string filter = cmbFilter.SelectedItem.ToString();

                foreach (var item in privacyItems)
                {
                    string cat = GetCategory(item.Name);
                    if (filter == showAll || filter == cat)
                    {
                        var lvi = new ListViewItem(item.Name) { Tag = item, Checked = chkAllPrivacy.Checked };
                        lvi.SubItems.Add(Lang.T("Status_Scanning", "Scanning..."));
                        lvi.SubItems.Add(item.Description);

                        if (cat == catSys) lvi.Group = grpSys;
                        else if (cat == catNet) lvi.Group = grpNet;
                        else if (cat == catAi) lvi.Group = grpAi;
                        else if (cat == catOffice) lvi.Group = grpOffice;
                        else if (cat == catApp) lvi.Group = grpApp;
                        else lvi.Group = grpHw;

                        lvPrivacy.Items.Add(lvi);
                    }
                }
                _ = RefreshPrivacyStatusAsync();
            };

            cmbFilter.SelectedIndexChanged += (s, e) => PopulatePrivacyList();
            chkAllPrivacy.CheckedChanged += (s, e) => { foreach (ListViewItem item in lvPrivacy.Items) item.Checked = chkAllPrivacy.Checked; };
            PopulatePrivacyList();

            Button btnCheck = new Button { Text = Lang.T("Btn_Check", "🔍 CHECK STATUS"), Top = 540, Left = 10, Width = 230, Height = 40, BackColor = Color.LightSkyBlue };
            Button btnBlock = new Button { Text = Lang.T("Btn_Block", "🛡️ BLOCK SELECTED"), Top = 540, Left = 250, Width = 230, Height = 40, BackColor = Color.IndianRed, ForeColor = Color.White };
            Button btnEnable = new Button { Text = Lang.T("Btn_Enable", "⚠️ ENABLE SELECTED"), Top = 540, Left = 490, Width = 230, Height = 40, BackColor = Color.DarkSeaGreen };

            Button btnRegWatchdog = new Button { Text = Lang.T("Btn_RegWatchdog", "⏰ ACTIVATE WATCHDOG (Autostart)"), Top = 590, Left = 10, Width = 310, Height = 40, BackColor = Color.LightSteelBlue, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            Button btnUnregWatchdog = new Button { Text = Lang.T("Btn_UnregWatchdog", "🗑️ REMOVE WATCHDOG"), Top = 590, Left = 330, Width = 240, Height = 40, BackColor = Color.MistyRose, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            Button btnRollback = new Button { Text = Lang.T("Btn_Rollback", "🔙 SYSTEM RESTORE MANAGEMENT"), Top = 590, Left = 580, Width = 320, Height = 40, BackColor = Color.DarkSlateBlue, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold) };

            btnCheck.Click += async (s, e) => await RefreshPrivacyStatusAsync();
            btnBlock.Click += async (s, e) => await ExecutePrivacyTweaksAsync(true);
            btnEnable.Click += async (s, e) => await ExecutePrivacyTweaksAsync(false);
            btnRollback.Click += async (s, e) => await ShowRestorePointsAsync();
            btnRegWatchdog.Click += (s, e) => {
                if (SystemUtils.RegisterWatchdog()) MessageBox.Show(Lang.T("Msg_WdAdded", "Success! Watchdog has been registered."), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            btnUnregWatchdog.Click += (s, e) => {
                if (SystemUtils.UnregisterWatchdog()) MessageBox.Show(Lang.T("Msg_WdRemoved", "Watchdog has been removed."), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            Button btnVpnMode = new Button { Text = Lang.T("Btn_VpnMode", "🌐 VPN / LAN COMPATIBILITY MODE"), Top = 540, Left = 730, Width = 260, Height = 40, BackColor = Color.Orange, ForeColor = Color.Black, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            btnVpnMode.Click += async (s, e) => {
                var confirm = MessageBox.Show(Lang.T("Msg_VpnPrompt", "Do you want to enable VPN and Local Network (LAN) friendly mode?\n\nThis will DISABLE the strictest network shields (Private DNS, SMB, NetBIOS, UPnP, NCSI, IPv6), making network shares available again.\n\nThe other shields remain intact. Continue?"), Lang.T("Title_Vpn", "Activate VPN Mode"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (confirm == DialogResult.Yes)
                {
                    this.Cursor = Cursors.WaitCursor;
                    string[] vpnItemsKeys = { "Quad9", "SMB", "NetBIOS", "UPnP", "SMHNR", "NCSI", "IPv6" };
                    foreach (ListViewItem lvi in lvPrivacy.Items)
                    {
                        if (lvi.Tag is PrivacyItem pItem && vpnItemsKeys.Any(k => pItem.Name.Contains(k)))
                        {
                            await Task.Run(() => { try { pItem.ApplyFunction(false); } catch { } });
                        }
                    }
                    await RefreshPrivacyStatusAsync();
                    this.Cursor = Cursors.Default;
                    MessageBox.Show(Lang.T("Msg_VpnSuccess", "VPN and LAN mode activated!"), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            tabPrivacy.Controls.AddRange(new Control[] { lblPrivDesc, chkAllPrivacy, lblFilter, cmbFilter, lvPrivacy, btnCheck, btnBlock, btnEnable, btnVpnMode, btnRegWatchdog, btnUnregWatchdog, btnRollback });

            // ==========================================================================================================
            // --- 2. FÜL: NYOMOK TISZTÍTÁSA ---
            // ==========================================================================================================
            TabPage tabCleanup = new TabPage(Lang.T("Tab_Cleanup", "💀 Cleanup"));
            Label lblCleanDesc = new Label
            {
                Text = Lang.T("Desc_Cleanup", "💡 GUIDE: This tab deletes hidden logs of events that happened in the PAST. Run a 'FORENSIC AUDIT' to assess, then use the 'DESTROY' button. Your personal files will not be deleted!"),
                Top = 10,
                Left = 10,
                Width = 1130,
                Height = 65,
                ForeColor = Color.DarkBlue,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            CheckBox chkAllCleanup = new CheckBox { Text = Lang.T("Chk_SelectAll", "☑ Select / Deselect All"), Top = 80, Left = 10, Width = 230, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            Label lblFilterClean = new Label { Text = Lang.T("Lbl_Filter", "Filter Category:"), Top = 82, Left = 250, Width = 130, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            ComboBox cmbFilterClean = new ComboBox { Top = 80, Left = 380, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9) };

            string cBrowser = Lang.T("CatClean_Browser", "🌐 Browsers & Internet");
            string cOffice = Lang.T("CatClean_Office", "📄 Microsoft Office Remains");
            string cWin = Lang.T("CatClean_Win", "💻 Windows Usage Traces");
            string cLog = Lang.T("CatClean_Log", "⚙️ System Logs & Blackboxes");
            string cTemp = Lang.T("CatClean_Temp", "🗑️ Temporary & Junk Files");

            cmbFilterClean.Items.AddRange(new string[] { showAll, cBrowser, cOffice, cWin, cLog, cTemp });
            cmbFilterClean.SelectedIndex = 0;

            lvCleanup = new ListView { Top = 115, Left = 10, Width = 1130, Height = 340, View = View.Details, CheckBoxes = true, FullRowSelect = true, GridLines = true };
            lvCleanup.Columns.Add(Lang.T("Col_Target", "Target (Evidence)"), 300);
            lvCleanup.Columns.Add(Lang.T("Col_Action", "What does it delete exactly?"), 1500);

            ListViewGroup grpBrowser = new ListViewGroup(cBrowser);
            ListViewGroup grpOfficeClean = new ListViewGroup(cOffice);
            ListViewGroup grpWinUse = new ListViewGroup(cWin);
            ListViewGroup grpLogs = new ListViewGroup(cLog);
            ListViewGroup grpTemp = new ListViewGroup(cTemp);
            lvCleanup.Groups.AddRange(new ListViewGroup[] { grpBrowser, grpOfficeClean, grpWinUse, grpLogs, grpTemp });

            Func<string, string> GetCleanCategory = (name) => {
                string lower = name.ToLower();
                if (lower.Contains("office") || lower.Contains("word") || lower.Contains("excel") || lower.Contains("outlook")) return cOffice;
                if (lower.Contains("böngésző") || lower.Contains("chrome") || lower.Contains("edge") || lower.Contains("firefox") || lower.Contains("dns") || lower.Contains("internet") || lower.Contains("jelszó") || lower.Contains("süti") || lower.Contains("browser") || lower.Contains("password") || lower.Contains("cookie") || lower.Contains("cache")) return cBrowser;
                if (lower.Contains("napló") || lower.Contains("event log") || lower.Contains("srum") || lower.Contains("usn") || lower.Contains("prefetch") || lower.Contains("feketedoboz") || lower.Contains("árnyékmásolat") || lower.Contains("registry") || lower.Contains("mft") || lower.Contains("log") || lower.Contains("blackbox") || lower.Contains("shadow")) return cLog;
                if (lower.Contains("temp") || lower.Contains("lomtár") || lower.Contains("cache") || lower.Contains("frissítés") || lower.Contains("update") || lower.Contains("szemét") || lower.Contains("store") || lower.Contains("recycle") || lower.Contains("junk")) return cTemp;
                return cWin;
            };

            Action PopulateCleanupList = () => {
                lvCleanup.Items.Clear();
                string filter = cmbFilterClean.SelectedItem.ToString();
                foreach (var item in cleanupItems)
                {
                    string cat = GetCleanCategory(item.Name);
                    if (filter == showAll || filter == cat)
                    {
                        var lvi = new ListViewItem(item.Name) { Tag = item, Checked = File.Exists(Path.Combine(Application.StartupPath, "settings.txt")) ? chkAllCleanup.Checked : item.DefaultChecked };
                        lvi.SubItems.Add(item.Description);

                        if (cat == cBrowser) lvi.Group = grpBrowser;
                        else if (cat == cOffice) lvi.Group = grpOfficeClean;
                        else if (cat == cWin) lvi.Group = grpWinUse;
                        else if (cat == cLog) lvi.Group = grpLogs;
                        else lvi.Group = grpTemp;

                        lvCleanup.Items.Add(lvi);
                    }
                }
            };

            cmbFilterClean.SelectedIndexChanged += (s, e) => PopulateCleanupList();
            chkAllCleanup.CheckedChanged += (s, e) => { foreach (ListViewItem item in lvCleanup.Items) item.Checked = chkAllCleanup.Checked; };
            PopulateCleanupList();

            Button btnAudit = new Button { Text = Lang.T("Btn_Audit", "🔍 FORENSIC AUDIT (What did the system find?)"), Top = 460, Left = 10, Width = 1130, Height = 40, BackColor = Color.LightYellow, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            Button btnClean = new Button { Text = Lang.T("Btn_Destroy", "💀 PERMANENT DESTRUCTION OF SELECTED TRACES"), Top = 510, Left = 10, Width = 840, Height = 55, BackColor = Color.OrangeRed, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold) };
            btnStopClean = new Button { Text = Lang.T("Btn_Stop", "⏹️ STOP"), Top = 510, Left = 860, Width = 280, Height = 55, BackColor = Color.DimGray, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold), Enabled = false };

            btnAudit.Click += async (s, e) => await RunForensicAuditAsync();
            btnClean.Click += async (s, e) => await ExecuteCleanupAsync();
            btnStopClean.Click += (s, e) => {
                if (_cleanupCts != null && !_cleanupCts.IsCancellationRequested)
                {
                    _cleanupCts.Cancel(); btnStopClean.Enabled = false; btnStopClean.Text = Lang.T("Btn_Stopping", "⏳ STOPPING...");
                }
            };

            tabCleanup.Controls.AddRange(new Control[] { lblCleanDesc, chkAllCleanup, lblFilterClean, cmbFilterClean, lvCleanup, btnAudit, btnClean, btnStopClean });

            // ==========================================================================================================
            // --- 3. FÜL: LOPAKODÁS (STEALTH) ---
            // ==========================================================================================================
            TabPage tabStealth = new TabPage(Lang.T("Tab_Stealth", "🎭 Stealth"));

            Label lblStealthDesc = new Label
            {
                Text = Lang.T("Desc_Stealth", "💡 GUIDE: This module makes the machine invisible and unidentifiable on local networks (Wi-Fi, Cafes, Routers). Settings immediately cut off network data leakage, while MAC and Hostname spoofers ensure anonymity."),
                Top = 15,
                Left = 20,
                Width = 1120,
                Height = 45,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.LightSkyBlue
            };

            GroupBox grpMac = new GroupBox { Text = Lang.T("Grp_Mac", "Dynamic MAC Spoofer"), Top = 70, Left = 20, Width = 540, Height = 230, ForeColor = Color.Yellow, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Label lblMacInfo = new Label { Text = Lang.T("Info_Mac", "⚙️ OPERATION: Generates a new physical ID for the Wi-Fi card every set minute.\n⚡ ACTIVATION: Immediate. Connection may drop for 1-2 seconds during switch.\n🔄 DEACTIVATION: Use 'Delete' button to permanently remove the task."), Top = 30, Left = 15, Width = 510, Height = 55, Font = new Font("Segoe UI", 8, FontStyle.Italic), ForeColor = Color.Silver };
            Label lblInterval = new Label { Text = Lang.T("Lbl_Interval", "Interval (min):"), Top = 100, Left = 20, Width = 150 };
            NumericUpDown numInterval = new NumericUpDown { Top = 98, Left = 180, Width = 80, Minimum = 5, Maximum = 600, Value = 60, BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.Yellow };

            Button btnEnableMac = new Button { Text = Lang.T("Btn_MacEn", "✅ ACTIVATE SCHEDULING"), Top = 140, Left = 20, Width = 240, Height = 40, BackColor = Color.FromArgb(0, 80, 0), ForeColor = Color.White };
            Button btnDisableMac = new Button { Text = Lang.T("Btn_MacDis", "🚫 DELETE SCHEDULING"), Top = 140, Left = 280, Width = 240, Height = 40, BackColor = Color.FromArgb(80, 0, 0), ForeColor = Color.White };
            Label lblMacStatus = new Label { Text = Lang.T("Status_MacWait", "STATUS: Waiting..."), Top = 190, Left = 20, Width = 500, ForeColor = Color.Gray, Font = new Font("Consolas", 11, FontStyle.Bold) };

            btnEnableMac.Click += (s, e) => {
                if (SystemUtils.RegisterMacSpooferTask((int)numInterval.Value)) { lblMacStatus.Text = Lang.T("Status_MacActive", "STATUS: ACTIVE SCHEDULING"); lblMacStatus.ForeColor = Color.Lime; MessageBox.Show(Lang.T("Msg_MacStart", "Dynamic MAC Spoofer started!"), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information); }
            };
            btnDisableMac.Click += (s, e) => { SystemUtils.UnregisterMacSpooferTask(); lblMacStatus.Text = Lang.T("Status_MacOff", "STATUS: OFF"); lblMacStatus.ForeColor = Color.Red; };
            grpMac.Controls.AddRange(new Control[] { lblMacInfo, lblInterval, numInterval, btnEnableMac, btnDisableMac, lblMacStatus });

            GroupBox grpOs = new GroupBox { Text = Lang.T("Grp_Os", "Identity & OS Fingerprint"), Top = 70, Left = 580, Width = 550, Height = 230, ForeColor = Color.Orange, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Label lblOsInfo = new Label { Text = Lang.T("Info_Os", "⚙️ OPERATION: Hostname disguises name on router, TTL disguises device type.\n⚠️ IMPORTANT: RESTART REQUIRED AFTER HOSTNAME CHANGE!\n⚡ ACTIVATION: TTL (Linux stealth) works after network card restart."), Top = 30, Left = 15, Width = 520, Height = 55, Font = new Font("Segoe UI", 8, FontStyle.Italic), ForeColor = Color.Silver };
            Label lblCurrentHost = new Label { Text = Lang.T("Lbl_Host", "Current hostname: ") + Environment.MachineName, Top = 90, Left = 20, Width = 510, ForeColor = Color.Yellow, Font = new Font("Consolas", 10, FontStyle.Bold) };
            Button btnRandomHost = new Button { Text = Lang.T("Btn_HostRand", "🎲 RANDOM HOSTNAME"), Top = 120, Left = 20, Width = 250, Height = 40, BackColor = Color.SaddleBrown, ForeColor = Color.White };
            Button btnCustomHost = new Button { Text = Lang.T("Btn_HostCust", "📝 ENTER CUSTOM NAME"), Top = 120, Left = 280, Width = 250, Height = 40, BackColor = Color.Peru, ForeColor = Color.White };
            Button btnTtlLinux = new Button { Text = Lang.T("Btn_TtlLin", "🐧 LINUX STEALTH (TTL=64)"), Top = 170, Left = 20, Width = 250, Height = 40, BackColor = Color.DarkOliveGreen, ForeColor = Color.White };
            Button btnTtlWin = new Button { Text = Lang.T("Btn_TtlWin", "🪟 WINDOWS RESET (TTL=128)"), Top = 170, Left = 280, Width = 250, Height = 40, BackColor = Color.DarkSlateGray, ForeColor = Color.White };

            btnRandomHost.Click += (s, e) => {
                string n = SystemUtils.RandomizeHostname();
                lblCurrentHost.Text = Lang.T("Lbl_HostNew", "NEW HOSTNAME: ") + n + " (Restart required!)"; lblCurrentHost.ForeColor = Color.OrangeRed;
                var prompt = MessageBox.Show(Lang.T("Msg_HostSet", "New computer name set: ") + n + Lang.T("Msg_HostRestart", "\n\nDo you want to restart the computer now?"), Lang.T("Title_Restart", "Restart"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (prompt == DialogResult.Yes) SystemUtils.RunProcess("shutdown", "/r /t 5 /c \"Hostname modified...\"");
            };
            btnTtlLinux.Click += (s, e) => { SystemUtils.SetOSFingerprintTTL(true); MessageBox.Show(Lang.T("Msg_TtlLin", "OS Fingerprint changed!\nNetwork scanners will now see your machine as a Linux/Android device."), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information); };
            btnTtlWin.Click += (s, e) => { SystemUtils.SetOSFingerprintTTL(false); MessageBox.Show(Lang.T("Msg_TtlWin", "OS Fingerprint restored to Windows default."), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information); };
            grpOs.Controls.AddRange(new Control[] { lblOsInfo, lblCurrentHost, btnRandomHost, btnCustomHost, btnTtlLinux, btnTtlWin });

            GroupBox grpWifi = new GroupBox { Text = Lang.T("Grp_Wifi", "Physical Network Protection"), Top = 320, Left = 20, Width = 540, Height = 230, ForeColor = Color.Cyan, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Label lblWifiInfo = new Label { Text = Lang.T("Info_Wifi", "⚙️ OPERATION: 'Radio Silence' forces manual Wi-Fi connection.\n🛡️ LAN ARMOR: Marks all networks as 'Public', so firewall protects maximally.\n⚡ ACTIVATION: Immediate. No restart needed."), Top = 30, Left = 15, Width = 510, Height = 55, Font = new Font("Segoe UI", 8, FontStyle.Italic), ForeColor = Color.Silver };
            Button btnWifiMute = new Button { Text = Lang.T("Btn_WifiMute", "🔇 RADIO SILENCE ON"), Top = 95, Left = 20, Width = 245, Height = 45, BackColor = Color.Teal, ForeColor = Color.White };
            Button btnWifiAuto = new Button { Text = Lang.T("Btn_WifiAuto", "✅ AUTO-WIFI RESET"), Top = 95, Left = 275, Width = 245, Height = 45, BackColor = Color.DarkSeaGreen, ForeColor = Color.White };
            Button btnPublicEnforce = new Button { Text = Lang.T("Btn_PubNet", "🛡️ ARMOR (PUBLIC)"), Top = 150, Left = 20, Width = 245, Height = 45, BackColor = Color.DarkBlue, ForeColor = Color.White };
            Button btnPrivateEnforce = new Button { Text = Lang.T("Btn_PrivNet", "🏠 PRIVATE NETWORK"), Top = 150, Left = 275, Width = 245, Height = 45, BackColor = Color.CornflowerBlue, ForeColor = Color.White };

            btnWifiMute.Click += (s, e) => { SystemUtils.SilenceWiFiProfiles(); MessageBox.Show(Lang.T("Msg_WifiMute", "Radio silence ordered! Your machine won't reveal where you've been."), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information); };
            btnWifiAuto.Click += (s, e) => { SystemUtils.RestoreWiFiProfiles(); MessageBox.Show(Lang.T("Msg_WifiAuto", "Wi-Fi Auto-connect restored!"), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information); };
            btnPublicEnforce.Click += (s, e) => { SystemUtils.EnforcePublicNetwork(); MessageBox.Show(Lang.T("Msg_PubNet", "LAN Armor activated! Network discovery and file sharing blocked."), Lang.T("Title_Armor", "Armor Active"), MessageBoxButtons.OK, MessageBoxIcon.Information); };
            btnPrivateEnforce.Click += (s, e) => { SystemUtils.RestorePrivateNetwork(); MessageBox.Show(Lang.T("Msg_PrivNet", "Network restored to Private (Home) mode. Shares work again."), Lang.T("Title_ArmorOff", "Armor Off"), MessageBoxButtons.OK, MessageBoxIcon.Information); };
            grpWifi.Controls.AddRange(new Control[] { lblWifiInfo, btnWifiMute, btnWifiAuto, btnPublicEnforce, btnPrivateEnforce });

            GroupBox grpFlush = new GroupBox { Text = Lang.T("Grp_Tactics", "Tactical Interventions"), Top = 320, Left = 580, Width = 550, Height = 230, ForeColor = Color.LimeGreen, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Label lblFlushInfo = new Label { Text = Lang.T("Info_Tactics", "⚙️ OPERATION: ARP/DNS flush clears network caches.\n🪓 GUILLOTINE: Aggressively restarts network card, cutting all live connections.\n⚡ ACTIVATION: Immediate. Interrupts downloads and browsing!"), Top = 30, Left = 15, Width = 520, Height = 55, Font = new Font("Segoe UI", 8, FontStyle.Italic), ForeColor = Color.Silver };
            Button btnArpFlush = new Button { Text = Lang.T("Btn_Flush", "🧹 FLUSH ARP & DNS TABLE"), Top = 95, Left = 20, Width = 510, Height = 40, BackColor = Color.FromArgb(0, 60, 40), ForeColor = Color.White, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            Button btnGuillotine = new Button { Text = Lang.T("Btn_Kill", "🪓 SESSION GUILLOTINE (SESSION KILL)"), Top = 145, Left = 20, Width = 510, Height = 45, BackColor = Color.DarkRed, ForeColor = Color.White, Font = new Font("Segoe UI", 11, FontStyle.Bold) };

            btnArpFlush.Click += (s, e) => { SystemUtils.RunProcess("netsh", "interface ip delete arpcache"); SystemUtils.RunProcess("ipconfig", "/flushdns"); MessageBox.Show(Lang.T("Msg_Flush", "Network cache cleared!"), Lang.T("Title_Cleared", "Footprints deleted"), MessageBoxButtons.OK, MessageBoxIcon.Information); };
            btnGuillotine.Click += (s, e) => {
                if (MessageBox.Show(Lang.T("Msg_KillPrompt", "Are you sure you want to activate the Guillotine?\n\nThis button immediately cuts off all live network connections and downloads!"), Lang.T("Title_Kill", "Session Kill Emergency"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    SystemUtils.ExecuteSessionGuillotine(); MessageBox.Show(Lang.T("Msg_KillDone", "All live network connections successfully cut off!"), Lang.T("Title_KillOn", "Guillotine Active"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            grpFlush.Controls.AddRange(new Control[] { lblFlushInfo, btnArpFlush, btnGuillotine });

            tabStealth.Controls.AddRange(new Control[] { lblStealthDesc, grpMac, grpOs, grpWifi, grpFlush });

            // ==========================================================================================================
            // --- 4. FÜL: SZEMÉT-APPOK (BLOATWARE) ---
            // ==========================================================================================================
            TabPage tabBloat = new TabPage(Lang.T("Tab_Bloat", "🗑️ Bloatware"));
            Label lblBloatDesc = new Label
            {
                Text = Lang.T("Desc_Bloat", "💡 GUIDE: Windows is full of factory and 3rd party (e.g., CCleaner, Avast) bloatware consuming memory. Select the unnecessary ones, and this module will ruthlessly remove them in the background via PowerShell."),
                Top = 10,
                Left = 10,
                Width = 1130,
                Height = 65,
                ForeColor = Color.DarkBlue,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            CheckBox chkAllBloat = new CheckBox { Text = Lang.T("Chk_SelectAll", "☑ Select / Deselect All"), Top = 80, Left = 10, Width = 230, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            Label lblFilterBloat = new Label { Text = Lang.T("Lbl_Filter", "Filter Category:"), Top = 82, Left = 250, Width = 130, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            ComboBox cmbFilterBloat = new ComboBox { Top = 80, Left = 380, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9) };

            string bWin = Lang.T("CatBloat_Win", "🪟 Windows Native Apps");
            string bOem = Lang.T("CatBloat_Oem", "💻 OEM Software");
            string bGame = Lang.T("CatBloat_Game", "🎮 Games & Entertainment");
            string bPup = Lang.T("CatBloat_Pup", "🛡️ Junk 3rd Party (PUP)");

            cmbFilterBloat.Items.AddRange(new string[] { showAll, bWin, bOem, bGame, bPup });
            cmbFilterBloat.SelectedIndex = 0;

            lvBloatware = new ListView { Top = 115, Left = 10, Width = 1130, Height = 380, View = View.Details, CheckBoxes = true, FullRowSelect = true, GridLines = true };
            lvBloatware.Columns.Add(Lang.T("Col_AppName", "App Name"), 250);
            lvBloatware.Columns.Add(Lang.T("Col_Package", "Package / Registry Key"), 180);
            lvBloatware.Columns.Add(Lang.T("Col_Harm", "Why is it harmful?"), 650);

            ListViewGroup grpWin = new ListViewGroup(bWin);
            ListViewGroup grpOem = new ListViewGroup(bOem);
            ListViewGroup grpGame = new ListViewGroup(bGame);
            ListViewGroup grpPups = new ListViewGroup(bPup);
            lvBloatware.Groups.AddRange(new ListViewGroup[] { grpWin, grpOem, grpGame, grpPups });

            Func<string, string> GetBloatCategory = (name) => {
                string lower = name.ToLower();
                if (lower.Contains("lenovo") || lower.Contains("dell") || lower.Contains("hp ") || lower.Contains("asus") || lower.Contains("acer") || lower.Contains("toshiba") || lower.Contains("oem")) return bOem;
                if (lower.Contains("ccleaner") || lower.Contains("iobit") || lower.Contains("driver") || lower.Contains("avast") || lower.Contains("avg") || lower.Contains("mcafee") || lower.Contains("opera") || lower.Contains("torrent") || lower.Contains("companion") || lower.Contains("antivirus")) return bPup;
                if (lower.Contains("xbox") || lower.Contains("candy") || lower.Contains("solitaire") || lower.Contains("játék") || lower.Contains("game")) return bGame;
                return bWin;
            };

            Action PopulateBloatwareList = () => {
                lvBloatware.Items.Clear();
                string filter = cmbFilterBloat.SelectedItem.ToString();
                foreach (var item in bloatwareItems)
                {
                    string cat = GetBloatCategory(item.Name);
                    if (filter == showAll || filter == cat)
                    {
                        var lvi = new ListViewItem(item.Name) { Tag = item, Checked = chkAllBloat.Checked };
                        lvi.SubItems.Add(item.SearchTerm); lvi.SubItems.Add(item.Reason);
                        if (cat == bWin) lvi.Group = grpWin; else if (cat == bOem) lvi.Group = grpOem; else if (cat == bGame) lvi.Group = grpGame; else lvi.Group = grpPups;
                        lvBloatware.Items.Add(lvi);
                    }
                }
            };
            cmbFilterBloat.SelectedIndexChanged += (s, e) => PopulateBloatwareList();
            chkAllBloat.CheckedChanged += (s, e) => { foreach (ListViewItem item in lvBloatware.Items) item.Checked = chkAllBloat.Checked; };
            PopulateBloatwareList();

            Button btnRemoveBloat = new Button { Text = Lang.T("Btn_BloatRemove", "🗑️ REMOVE SELECTED APPS (Please be patient!)"), Top = 510, Left = 10, Width = 1130, Height = 55, BackColor = Color.SlateGray, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold) };
            btnRemoveBloat.Click += async (s, e) => await ExecuteBloatwareRemovalAsync();

            tabBloat.Controls.AddRange(new Control[] { lblBloatDesc, chkAllBloat, lblFilterBloat, cmbFilterBloat, lvBloatware, btnRemoveBloat });

            // ==========================================================================================================
            // --- 5. FÜL: METAADAT RADÍR ---
            // ==========================================================================================================
            TabPage tabExif = new TabPage(Lang.T("Tab_Exif", "📸 Metadata Eraser"));
            Label lblExifDesc = new Label { Text = Lang.T("Desc_Exif", "💡 GUIDE: Permanent deletion and falsification of hidden GPS and camera data (EXIF) in photos and file dates.\n\n⚠️ IMPORTANT: Due to Admin rights, Windows blocks simple Drag & Drop. Use the 'Add Files...' button below!"), Top = 10, Left = 20, Width = 1120, Height = 85, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.DarkBlue };
            lstExif = new ListBox { Top = 100, Left = 20, Width = 1120, Height = 340, AllowDrop = true, Font = new Font("Segoe UI", 10) };
            Button btnAddFiles = new Button { Text = Lang.T("Btn_AddFiles", "➕ Add Files..."), Top = 450, Left = 20, Width = 180, Height = 35 };
            Button btnClearList = new Button { Text = Lang.T("Btn_ClearList", "❌ Clear List"), Top = 450, Left = 210, Width = 150, Height = 35 };
            Button btnStrip = new Button { Text = Lang.T("Btn_StripExif", "📸 PERMANENTLY ERASE METADATA & TRACES"), Top = 500, Left = 20, Width = 1120, Height = 65, BackColor = Color.DarkViolet, ForeColor = Color.White, Font = new Font("Segoe UI", 14, FontStyle.Bold) };

            btnAddFiles.Click += (s, e) => { using (OpenFileDialog ofd = new OpenFileDialog { Multiselect = true }) if (ofd.ShowDialog() == DialogResult.OK) foreach (var f in ofd.FileNames) if (!lstExif.Items.Contains(f)) lstExif.Items.Add(f); };
            btnClearList.Click += (s, e) => lstExif.Items.Clear();
            btnStrip.Click += async (s, e) => await ExecuteExifStripAsync();
            tabExif.Controls.AddRange(new Control[] { lblExifDesc, lstExif, btnAddFiles, btnClearList, btnStrip });

            // ==========================================================================================================
            // --- 6. FÜL: FÁJLMEGSEMMISÍTŐ ÉS SZABADHELY TÖRLŐ ---
            // ==========================================================================================================
            TabPage tabShredder = new TabPage(Lang.T("Tab_Shredder", "🔥 File Shredder"));
            Label lblShredGuide = new Label { Text = Lang.T("Desc_Shredder", "💡 GUIDE: Use this tab for the PERMANENT destruction of unwanted data. Please select a method below!"), Top = 10, Left = 20, Width = 1120, Height = 40, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Color.DarkRed };
            Label lblFolderTitle = new Label { Text = Lang.T("Lbl_ShredDir", "📁 DESTROY SPECIFIC FOLDER"), Top = 60, Left = 20, Width = 400, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.White };
            txtShredPath = new TextBox { Top = 90, Left = 20, Width = 960, Height = 30, ReadOnly = true, Font = new Font("Segoe UI", 11) };
            Button btnBrowse = new Button { Text = Lang.T("Btn_Browse", "📁 Select Folder..."), Top = 88, Left = 990, Width = 150, Height = 32 };
            btnShred = new Button { Text = Lang.T("Btn_Shred", "🔥 PERMANENTLY DESTROY SELECTED FOLDER"), Top = 135, Left = 20, Width = 1120, Height = 55, BackColor = Color.DarkRed, ForeColor = Color.White, Font = new Font("Segoe UI", 14, FontStyle.Bold) };

            btnBrowse.Click += (s, e) => { using (FolderBrowserDialog fbd = new FolderBrowserDialog()) if (fbd.ShowDialog() == DialogResult.OK) txtShredPath.Text = fbd.SelectedPath; };
            btnShred.Click += async (s, e) => await ExecuteShredderAsync();

            Label lblFreeSpaceDesc = new Label { Text = Lang.T("Desc_FreeSpace", "ℹ️ WHAT IS THIS? Destroys invisible remnants of normally deleted files on the empty areas of the drive. Your existing files are completely SAFE!\n\n🚀 SSD: Hardware ReTrim command (Fast, saves lifespan).\n🐢 HDD: Military overwrite (Can take 1-5 hours!)."), Top = 260, Left = 20, Width = 1120, Height = 130, Font = new Font("Segoe UI", 9, FontStyle.Italic), ForeColor = Color.LightSkyBlue };
            Label lblFreeSpaceTitle = new Label { Text = Lang.T("Lbl_FreeSpace", "💽 WIPE FREE SPACE ON ENTIRE DRIVE:"), Top = 400, Left = 20, Width = 600, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.White };
            ComboBox cmbDrives = new ComboBox { Top = 440, Left = 20, Width = 120, Font = new Font("Segoe UI", 14), DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady)) cmbDrives.Items.Add(drive.Name);
            if (cmbDrives.Items.Count > 0) cmbDrives.SelectedIndex = 0;

            CheckBox chkSlackSpace = new CheckBox { Text = Lang.T("Chk_Slack", " Extreme: Overwrite Slack Space too (Very slow Cipher method even on SSDs!)"), Top = 445, Left = 160, Width = 900, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Color.IndianRed };
            Button btnWipeFreeSpace = new Button { Text = Lang.T("Btn_WipeFree", "🧹 WIPE FREE SPACE ON SELECTED DRIVE"), Top = 485, Left = 20, Width = 1120, Height = 45, BackColor = Color.DarkSlateBlue, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold) };

            btnWipeFreeSpace.Click += async (s, e) => {
                if (cmbDrives.SelectedItem == null) return;
                string selectedDrive = cmbDrives.SelectedItem.ToString();
                bool forceSlackWipe = chkSlackSpace.Checked;
                var confirm = MessageBox.Show(Lang.T("Msg_WipePrompt", "ATTENTION: Start wiping free space on drive ") + selectedDrive + "?\n\nYour existing files will NOT be deleted!", Lang.T("Title_Confirm", "Jóváhagyás"), MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (confirm == DialogResult.Yes)
                {
                    this.Cursor = Cursors.WaitCursor; lblStatus.Text = Lang.T("Status_Wiping", "Wiping free space on drive ") + selectedDrive + "...";
                    progressBar.Style = ProgressBarStyle.Marquee; progressBar.Visible = true;
                    await Task.Run(() => SystemUtils.IntelligentFreeSpaceWipe(selectedDrive, forceSlackWipe));
                    progressBar.Visible = false; lblStatus.Text = Lang.T("Status_Done", "Done."); this.Cursor = Cursors.Default;
                    MessageBox.Show(Lang.T("Msg_WipeSuccess", "Free space on drive successfully wiped!"), Lang.T("Title_Success", "Siker"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            tabShredder.Controls.AddRange(new Control[] { lblShredGuide, lblFolderTitle, txtShredPath, btnBrowse, btnShred, lblFreeSpaceDesc, lblFreeSpaceTitle, cmbDrives, chkSlackSpace, btnWipeFreeSpace });

            // ==========================================================================================================
            // --- 7. FÜL: HARDVER & UPDATE PAJZS ---
            // ==========================================================================================================
            TabPage tabExtraShield = new TabPage(Lang.T("Tab_Hardware", "⚙️ Hardware & Update Shield"));
            Label lblExtraDesc = new Label { Text = Lang.T("Desc_Hardware", "💡 GUIDE: Most drastic interventions. Block physical devices (Camera, Mic, USB) and critical services (Update, Defender, RDP) at kernel level. Settings apply immediately!"), Top = 10, Left = 20, Width = 1120, Height = 45, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.DarkBlue };

            int leftCol = 40, rightCol = 600, btnWidth = 230;

            Label lblCam = new Label { Text = Lang.T("Lbl_Cam", "📸 Physical Webcam Kill-Switch:"), Top = 70, Left = leftCol, Width = 300, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            btnCamOff = new Button { Text = Lang.T("Btn_CamOff", "🚫 BLOCK CAMERA"), Top = 100, Left = leftCol, Width = btnWidth, Height = 45, BackColor = Color.IndianRed, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Button btnCamOn = new Button { Text = Lang.T("Btn_CamOn", "✅ ENABLE CAMERA"), Top = 100, Left = leftCol + btnWidth + 10, Width = btnWidth, Height = 45, BackColor = Color.DarkSeaGreen, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnCamOff.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleCamera(true)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };
            btnCamOn.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleCamera(false)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };

            Label lblMic = new Label { Text = Lang.T("Lbl_Mic", "🎤 Physical Mic Kill-Switch:"), Top = 160, Left = leftCol, Width = 300, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            btnMicOff = new Button { Text = Lang.T("Btn_MicOff", "🚫 BLOCK MIC"), Top = 190, Left = leftCol, Width = btnWidth, Height = 45, BackColor = Color.IndianRed, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Button btnMicOn = new Button { Text = Lang.T("Btn_MicOn", "✅ ENABLE MIC"), Top = 190, Left = leftCol + btnWidth + 10, Width = btnWidth, Height = 45, BackColor = Color.DarkSeaGreen, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnMicOff.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleMicrophone(true)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };
            btnMicOn.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleMicrophone(false)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };

            Label lblBT = new Label { Text = Lang.T("Lbl_BT", "📻 Bluetooth Radio Kill-Switch:"), Top = 250, Left = leftCol, Width = 300, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            btnBTOff = new Button { Text = Lang.T("Btn_BTOff", "🚫 BLOCK BLUETOOTH"), Top = 280, Left = leftCol, Width = btnWidth, Height = 45, BackColor = Color.IndianRed, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Button btnBTOn = new Button { Text = Lang.T("Btn_BTOn", "✅ ENABLE BLUETOOTH"), Top = 280, Left = leftCol + btnWidth + 10, Width = btnWidth, Height = 45, BackColor = Color.DarkSeaGreen, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnBTOff.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleBluetooth(true)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };
            btnBTOn.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleBluetooth(false)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };

            Label lblUSB = new Label { Text = Lang.T("Lbl_USB", "💾 USB Storage Blocker (Port-Lock):"), Top = 340, Left = leftCol, Width = 350, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            btnUsbOff = new Button { Text = Lang.T("Btn_UsbOff", "🚫 BLOCK USB DRIVE"), Top = 370, Left = leftCol, Width = btnWidth, Height = 45, BackColor = Color.Firebrick, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Button btnUsbOn = new Button { Text = Lang.T("Btn_UsbOn", "✅ ENABLE USB DRIVE"), Top = 370, Left = leftCol + btnWidth + 10, Width = btnWidth, Height = 45, BackColor = Color.MediumSeaGreen, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnUsbOff.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleUSBStorage(true)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };
            btnUsbOn.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleUSBStorage(false)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };

            Label lblWu = new Label { Text = Lang.T("Lbl_Wu", "🔄 Windows Update Blocker:"), Top = 70, Left = rightCol, Width = 350, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            btnWuOff = new Button { Text = Lang.T("Btn_WuOff", "🛑 BLOCK UPDATE"), Top = 100, Left = rightCol, Width = btnWidth, Height = 45, BackColor = Color.DarkRed, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Button btnWuOn = new Button { Text = Lang.T("Btn_WuOn", "🔄 ENABLE UPDATE"), Top = 100, Left = rightCol + btnWidth + 10, Width = btnWidth, Height = 45, BackColor = Color.Teal, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnWuOff.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleWindowsUpdate(true)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };
            btnWuOn.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleWindowsUpdate(false)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };

            Label lblDef = new Label { Text = Lang.T("Lbl_Def", "🛡️ Windows Defender Blocker:"), Top = 160, Left = rightCol, Width = 350, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            btnDefOff = new Button { Text = Lang.T("Btn_DefOff", "🛑 BLOCK DEFENDER"), Top = 190, Left = rightCol, Width = btnWidth, Height = 45, BackColor = Color.DarkRed, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Button btnDefOn = new Button { Text = Lang.T("Btn_DefOn", "✅ ENABLE DEFENDER"), Top = 190, Left = rightCol + btnWidth + 10, Width = btnWidth, Height = 45, BackColor = Color.Teal, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnDefOff.Click += async (s, e) => {
                var res = MessageBox.Show(Lang.T("Msg_DefManual", "MANUAL ACTION REQUIRED!\n\nPlease turn off Tamper Protection in the Windows Security window that opens next!"), Lang.T("Title_Def", "Warning"), MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
                if (res == DialogResult.OK)
                {
                    SystemUtils.RunProcess("explorer.exe", "windowsdefender://threatsettings/");
                    if (MessageBox.Show(Lang.T("Msg_DefConfirm", "Press OK if you have turned off Tamper Protection."), Lang.T("Title_Confirm", "Confirm"), MessageBoxButtons.OKCancel) == DialogResult.OK)
                    {
                        this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleDefender(true)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default;
                    }
                }
            };
            btnDefOn.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleDefender(false)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };

            Label lblRDP = new Label { Text = Lang.T("Lbl_Rdp", "💻 Remote Desktop (RDP) Blocker:"), Top = 250, Left = rightCol, Width = 350, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            btnRDPOff = new Button { Text = Lang.T("Btn_RdpOff", "🛑 BLOCK RDP"), Top = 280, Left = rightCol, Width = btnWidth, Height = 45, BackColor = Color.DarkRed, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Button btnRDPOn = new Button { Text = Lang.T("Btn_RdpOn", "✅ ENABLE RDP"), Top = 280, Left = rightCol + btnWidth + 10, Width = btnWidth, Height = 45, BackColor = Color.Teal, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnRDPOff.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleRDP(true)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };
            btnRDPOn.Click += async (s, e) => { this.Cursor = Cursors.WaitCursor; await Task.Run(() => SystemUtils.ToggleRDP(false)); await RefreshExtraShieldStatusAsync(); this.Cursor = Cursors.Default; };

            Button btnPanic = new Button { Text = Lang.T("Btn_Panic", "🚑 NETWORK PANIC BUTTON (Restores network to Factory Defaults if internet is lost)"), Top = 450, Left = leftCol, Width = 1050, Height = 60, BackColor = Color.RoyalBlue, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnPanic.Click += async (s, e) => {
                if (MessageBox.Show(Lang.T("Msg_Panic", "Reset network to factory defaults?"), "Panic", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    this.Cursor = Cursors.WaitCursor; progressBar.Style = ProgressBarStyle.Marquee; progressBar.Visible = true;
                    await Task.Run(() => {
                        try { File.WriteAllText(@"C:\Windows\System32\drivers\etc\hosts", "# Reset"); } catch { }
                        SystemUtils.RunProcess("netsh", "winsock reset"); SystemUtils.RunProcess("netsh", "int ip reset");
                        SystemUtils.RunProcess("ipconfig", "/flushdns");
                    });
                    progressBar.Visible = false; this.Cursor = Cursors.Default;
                    MessageBox.Show(Lang.T("Msg_PanicDone", "Network reset. Please RESTART the PC!"), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            tabExtraShield.Controls.AddRange(new Control[] { lblExtraDesc, lblCam, btnCamOff, btnCamOn, lblMic, btnMicOff, btnMicOn, lblBT, btnBTOff, btnBTOn, lblUSB, btnUsbOff, btnUsbOn, lblWu, btnWuOff, btnWuOn, lblDef, btnDefOff, btnDefOn, lblRDP, btnRDPOff, btnRDPOn, btnPanic });

            // ==========================================================================================================
            // --- 8. FÜL: RÉSZLETES HASZNÁLATI ÚTMUTATÓ (KÉZIKÖNYV) ---
            // ==========================================================================================================
            TabPage tabManual = new TabPage(Lang.T("Tab_Manual", "📖 Manual"));

            RichTextBox rtbManual = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.LightGray,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 11),
                Padding = new Padding(20)
            };

            // --- Kétnyelvű formázott szöveg építése ---
            rtbManual.SelectionFont = new Font("Segoe UI", 18, FontStyle.Bold);
            rtbManual.SelectionColor = Color.LimeGreen;
            rtbManual.AppendText(Lang.T("Man_Header", "ULTIMATE PRIVACY & FORENSIC SHIELD - DETAILED MANUAL\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 14, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Sec1_Title", "1. WHAT DOES THIS PROGRAM DO EXACTLY?\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.AppendText(Lang.T("Man_Sec1_Body", "Imagine your computer as a glass house: Windows is factory-set so that big corporations can constantly look in. This program installs armor on your privacy.\n"));

            rtbManual.SelectionColor = Color.LightSkyBlue;
            rtbManual.AppendText(Lang.T("Man_Point1_Head", "• Block future spying: "));
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Point1_Body", "Disables hidden data leakage. Prevents your typed words, voice, and camera data from being sent to the cloud.\n"));

            rtbManual.SelectionColor = Color.LightSkyBlue;
            rtbManual.AppendText(Lang.T("Man_Point2_Head", "• Erase past traces: "));
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Point2_Body", "Clears 'black boxes' (hidden logs) showing what files you opened and when.\n"));

            rtbManual.SelectionColor = Color.LightSkyBlue;
            rtbManual.AppendText(Lang.T("Man_Point3_Head", "• Disconnect hardware: "));
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Point3_Body", "Physically disables mic, camera, and USB at the deepest level.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 14, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Sec2_Title", "2. WHEN IS IT USEFUL?\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.AppendText(Lang.T("Man_Sec2_Intro", "The program is versatile. Common examples:\n"));

            rtbManual.AppendText("• ");
            rtbManual.SelectionFont = new Font("Segoe UI", 11, FontStyle.Bold);
            rtbManual.AppendText(Lang.T("Man_Case1_Head", "Privacy recovery: "));
            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.AppendText(Lang.T("Man_Case1_Body", "If you are bothered by AI and Windows profiling you constantly.\n"));

            rtbManual.AppendText("• ");
            rtbManual.SelectionFont = new Font("Segoe UI", 11, FontStyle.Bold);
            rtbManual.AppendText(Lang.T("Man_Case2_Head", "Secure device sale: "));
            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.AppendText(Lang.T("Man_Case2_Body", "Emptying the recycle bin does not delete files. The shredder guarantees data is unrecoverable.\n"));

            rtbManual.AppendText("• ");
            rtbManual.SelectionFont = new Font("Segoe UI", 11, FontStyle.Bold);
            rtbManual.AppendText(Lang.T("Man_Case3_Head", "Hermetic offline environment: "));
            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.AppendText(Lang.T("Man_Case3_Body", "When you want to work without Windows Update and notifications driving you crazy.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 14, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Sec3_Title", "3. WHY IS THIS SOFTWARE SPECIAL?\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.AppendText(Lang.T("Man_Sec3_Intro", "Normally you would need 3-4 expensive programs for this. We stand out in two ways:\n"));

            rtbManual.SelectionColor = Color.LightCoral;
            rtbManual.AppendText(Lang.T("Man_Spec1_Head", "1. Smart Hardware Protection: "));
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Spec1_Body", "Old shredders ruin SSDs. We use hardware ReTrim for SSDs to save lifespan.\n"));

            rtbManual.SelectionColor = Color.LightCoral;
            rtbManual.AppendText(Lang.T("Man_Spec2_Head", "2. The Silent Watchdog: "));
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Spec2_Body", "Microsoft turns telemetry back on during updates. Our Watchdog silently restores your blocks upon login.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 14, FontStyle.Bold);
            rtbManual.SelectionColor = Color.Gold;
            rtbManual.AppendText(Lang.T("Man_Guide_Header", "--- DETAILED GUIDE (TAB BY TAB) ---\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 12, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Tab1_Title", "🛡️ 1. PRIVACY (Ghost Mode)\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Tab1_Body", "Select the items and click BLOCK. Do this once, shields stay active.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 12, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Tab2_Title", "🧹 2. CLEANUP (Forensic)\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Tab2_Intro", "Used to erase the past.\n"));
            rtbManual.SelectionColor = Color.IndianRed;
            rtbManual.AppendText(Lang.T("Man_Warning", "WARNING! "));
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Tab2_Body", "If you check 'Browser Saved Passwords', you will be logged out of websites.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 12, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Tab3_Title", "🎭 3. STEALTH\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Tab3_Body", "MAC spoofing ensures routers cannot track your device.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 12, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Tab45_Title", "🗑️ 4. BLOATWARE & 📷 5. EXIF ERASER\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Tab45_Body", "Remove factory ad-games and strip hidden GPS coordinates from photos.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 12, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Tab6_Title", "🔥 6. FILE SHREDDER\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Tab6_Body", "Wipe free space to destroy invisible remnants of previously deleted files.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 12, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Tab7_Title", "🛑 7. HARDWARE SHIELD\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 11);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Tab7_Body", "Hardware-level kill switches for Camera, Mic, and USB.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 10, FontStyle.Italic);
            rtbManual.SelectionColor = Color.Gray;
            rtbManual.AppendText(Lang.T("Man_FinalAdvice", "Final advice: Do not turn off the PC during cleanup processes."));

            // --- JOGI NYILATKOZAT ---
            rtbManual.AppendText("\n\n----------------------------------------------------------------------\n");
            rtbManual.SelectionFont = new Font("Segoe UI", 14, FontStyle.Bold);
            rtbManual.SelectionColor = Color.OrangeRed;
            rtbManual.AppendText(Lang.T("Man_Legal_Header", "LEGAL DISCLAIMER\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 10, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Legal_P1_Title", "1. Terms of use\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 10);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Legal_P1_Body", "Running this software is voluntary and at your own risk.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 10, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Legal_P2_Title", "2. As-Is Warranty\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 10);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Legal_P2_Body", "The developer offers no warranty for flawless operation.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 10, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Legal_P3_Title", "3. Limitation of liability\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 10);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Legal_P3_Body", "The developer is not liable for direct/indirect damages, data loss, or instability.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 10, FontStyle.Bold);
            rtbManual.SelectionColor = Color.White;
            rtbManual.AppendText(Lang.T("Man_Legal_P4_Title", "4. User responsibility\n"));
            rtbManual.SelectionFont = new Font("Segoe UI", 10);
            rtbManual.SelectionColor = Color.LightGray;
            rtbManual.AppendText(Lang.T("Man_Legal_P4_Body", "The developer is not liable for illegal use or unauthorized modifications.\n\n"));

            rtbManual.SelectionFont = new Font("Segoe UI", 11, FontStyle.Bold);
            rtbManual.SelectionColor = Color.OrangeRed;
            rtbManual.AppendText(Lang.T("Man_Legal_Footer", "By running this software, you waive all damage claims against the developer."));

            rtbManual.SelectionStart = 0;
            rtbManual.ScrollToCaret();

            tabManual.Controls.Add(rtbManual);

            // ==========================================================================================================
            // --- 9. FÜL: NÉVJEGY / KÉSZÍTŐ (ABOUT) ---
            // ==========================================================================================================
            TabPage tabAbout = new TabPage(Lang.T("Tab_About", "ℹ️ About"));

            Panel pnlAbout = new Panel { Size = new Size(800, 520), Location = new Point(180, 40), BackColor = Color.FromArgb(35, 35, 35), BorderStyle = BorderStyle.FixedSingle };

            Label lblTitle = new Label { Text = "ULTIMATE PRIVACY & FORENSIC SHIELD", Top = 20, Left = 0, Width = 800, Height = 40, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Color.LimeGreen };
            Label lblVersion = new Label { Text = "Version 27.1 Build: 2026.04.27", Top = 65, Left = 0, Width = 800, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 10, FontStyle.Italic), ForeColor = Color.Gray };

            Label lblAuthor = new Label { Text = Lang.T("Lbl_Author", "Created by: Gyula Tajti"), Top = 270, Left = 0, Width = 800, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.White };
            Label lblEmail = new Label { Text = "Contact: gyula.tajti@gmail.com", Top = 310, Left = 0, Width = 800, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 11), ForeColor = Color.LightSkyBlue };
            Label lblLegalInfo = new Label { Text = Lang.T("Lbl_Legal", "DISCLAIMER:\nThis software is provided 'as is'. The creator assumes no liability for data loss or system errors. Use at your own risk."), Top = 360, Left = 100, Width = 600, Height = 120, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9), ForeColor = Color.DarkGray };

            pnlAbout.Controls.AddRange(new Control[] { lblTitle, lblVersion, lblAuthor, lblEmail, lblLegalInfo });
            tabAbout.Controls.Add(pnlAbout);

            // --- ALSÓ VEZÉRLŐK (POZÍCIÓ JAVÍTÁSA AZ ÁTFEDÉS MIATT) ---
            lblStatus = new Label { Text = Lang.T("Status_Ready", "System ready. Choose an action!"), Top = 700, Left = 15, Width = 1150, Height = 20, ForeColor = Color.DarkSlateGray, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            progressBar = new ProgressBar { Top = 720, Left = 15, Width = 1150, Height = 10, Style = ProgressBarStyle.Continuous, Visible = false };

            Button btnManualSave = new Button { Text = Lang.T("Btn_Save", "💾 SAVE SETTINGS"), Top = 750, Left = 15, Width = 300, Height = 40, BackColor = Color.FromArgb(0, 120, 215), ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnManualSave.Click += (s, e) => { SaveCheckboxStates(); MessageBox.Show(Lang.T("Msg_Save", "Settings saved successfully!"), Lang.T("Title_Save", "Save"), MessageBoxButtons.OK, MessageBoxIcon.Information); };

            Button btnManualLoad = new Button { Text = Lang.T("Btn_Load", "🔄 LOAD SETTINGS"), Top = 750, Left = 325, Width = 300, Height = 40, BackColor = Color.FromArgb(45, 45, 45), ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnManualLoad.Click += (s, e) => { LoadCheckboxStates(); MessageBox.Show(Lang.T("Msg_Load", "Settings loaded!"), Lang.T("Title_Load", "Load"), MessageBoxButtons.OK, MessageBoxIcon.Information); };

            Button btnLang = new Button
            {
                Text = Lang.CurrentLanguage == "en" ? "🇭🇺 MAGYAR NYELV (HUNGARIAN)" : "🇬🇧 ENGLISH LANGUAGE",
                Top = 750,
                Left = 915,
                Width = 250,
                Height = 40,
                BackColor = Color.FromArgb(70, 70, 70),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            btnLang.Click += (s, e) => {
                string newLang = Lang.CurrentLanguage == "en" ? "hu" : "en";
                string configPath = Path.Combine(Application.StartupPath, "settings.txt");
                var lines = File.Exists(configPath) ? File.ReadAllLines(configPath).ToList() : new List<string>();
                lines.RemoveAll(l => l.StartsWith("Language="));
                lines.Insert(0, "Language=" + newLang);
                File.WriteAllLines(configPath, lines);

                string msg = newLang == "hu" ? "Nyelv megváltoztatva! A program újraindul." : "Language changed! The program will restart.";
                MessageBox.Show(msg, Lang.T("Title_Info", "Information"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                SystemUtils.RunProcess("cmd.exe", "/c ping 127.0.0.1 -n 2 > nul & start \"\" \"" + Application.ExecutablePath + "\"");
                Environment.Exit(0);
            };

            this.Controls.Add(btnManualSave);
            this.Controls.Add(btnManualLoad);
            this.Controls.Add(btnLang);

            tabControl.TabPages.AddRange(new TabPage[] { tabPrivacy, tabCleanup, tabStealth, tabBloat, tabExif, tabShredder, tabExtraShield, tabManual, tabAbout });
            this.Controls.Add(tabControl);
            this.Controls.Add(progressBar);
            this.Controls.Add(lblStatus);

            this.Shown += async (s, e) => { await RefreshPrivacyStatusAsync(); await RefreshExtraShieldStatusAsync(); };
            LoadCheckboxStates();
            ApplyDarkTheme(this);

            this.FormClosing += (s, e) => {
                try { foreach (var p in Process.GetProcessesByName("cipher")) { p.Kill(); } } catch { }
            };
        }

        private async Task<Tuple<int, long>> CalculateDirtinessAsync()
        {
            int files = 0; long bytes = 0;
            await Task.Run(() => {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string roamApp = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

                Action<Tuple<int, long>> add = (t) => { files += t.Item1; bytes += t.Item2; };

                string winFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                string sysFolder = Environment.GetFolderPath(Environment.SpecialFolder.System);
                string pDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                string sysRoot = Path.GetPathRoot(Environment.SystemDirectory);

                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Microsoft\Windows\Explorer"), "*cache*.db"));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Google\Chrome\User Data\Default"), "*.*"));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Microsoft\Edge\User Data\Default"), "*.*"));
                add(SystemUtils.ScanDirectory(Path.Combine(roamApp, @"Mozilla\Firefox\Profiles"), "*.*"));
                add(SystemUtils.ScanDirectory(Path.Combine(winFolder, "Prefetch"), "*.pf"));
                add(SystemUtils.ScanDirectory(Path.GetTempPath()));
                add(SystemUtils.ScanDirectory(Path.Combine(winFolder, "Temp")));
                add(SystemUtils.ScanDirectory(Path.Combine(sysFolder, @"winevt\Logs"), "*.evtx"));
                add(SystemUtils.ScanDirectory(Path.Combine(winFolder, "Minidump")));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"CrashDumps")));
                add(SystemUtils.ScanDirectory(Path.Combine(pDataFolder, @"Microsoft\Windows\WER\ReportArchive")));
                add(SystemUtils.ScanDirectory(Path.Combine(sysFolder, "sru")));
                add(SystemUtils.ScanDirectory(Path.Combine(roamApp, @"discord\Cache")));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"ViberPC\data\Cache")));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"CoreAIPlatform\Recorder")));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Microsoft\Edge\User Data\Default\ExtractedStorage")));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Microsoft\Windows\Clipboard")));
                add(SystemUtils.ScanDirectory(Path.Combine(sysRoot, "$Windows.~BT"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(sysRoot, "$Windows.~WS"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Microsoft\CryptnetUrlCache"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(roamApp, @"Microsoft\CryptnetUrlCache"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalCache"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Packages\windows.immersivecontrolpanel_cw5n1h2txyewy\LocalState\Indexed"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(sysFolder, @"LogFiles\Firewall"), "pfirewall*.log", true));
                add(SystemUtils.ScanDirectory(Path.Combine(pDataFolder, @"Microsoft\User Account Pictures"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Microsoft\Windows\Notifications"), "*.db", true));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState"), "state.json"));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Google\Chrome\User Data\Crashpad"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Microsoft\Edge\User Data\Crashpad"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Google\Chrome\User Data\BrowserMetrics"), "*.*", true));
                add(SystemUtils.ScanDirectory(Path.Combine(localApp, @"Microsoft\Edge\User Data\BrowserMetrics"), "*.*", true));
                add(SystemUtils.ScanDirectory(@"C:\ProgramData\Intel\Telemetry", "*.*", true));
                add(SystemUtils.ScanDirectory(@"C:\ProgramData\LGHUB\depots", "*.*", true));
                add(SystemUtils.ScanDirectory(@"C:\ProgramData\Google\Update\Log", "*.log", true));
                add(SystemUtils.ScanDirectory(@"C:\ProgramData\Microsoft\EdgeUpdate\Log", "*.log", true));
            });
            return new Tuple<int, long>(files, bytes);
        }

        private async Task RefreshPrivacyStatusAsync()
        {
            _privacyRefreshGeneration++;
            int currentGen = _privacyRefreshGeneration;

            try
            {
                lblStatus.Text = Lang.T("Status_Refreshing", "Checking status...");
                progressBar.Visible = true;

                int totalItems = lvPrivacy.Items.Count;
                if (totalItems == 0) return;

                progressBar.Maximum = totalItems;
                progressBar.Value = 0;

                for (int i = 0; i < totalItems; i++)
                {
                    if (currentGen != _privacyRefreshGeneration) return;
                    if (i >= lvPrivacy.Items.Count) break;

                    ListViewItem lvi = lvPrivacy.Items[i];
                    if (lvi.Tag is PrivacyItem pItem)
                    {
                        bool isBlocked = await Task.Run(() => pItem.CheckFunction() == 1);
                        if (currentGen != _privacyRefreshGeneration) return;

                        lvi.SubItems[1].Text = isBlocked ? Lang.T("Status_Blocked", "BLOCKED") : Lang.T("Status_Enabled", "ENABLED");
                        lvi.SubItems[1].ForeColor = isBlocked ? Color.MediumSeaGreen : Color.IndianRed;
                        lvi.UseItemStyleForSubItems = false;
                    }
                    if (progressBar.Value < progressBar.Maximum) progressBar.Value++;
                }
            }
            finally
            {
                if (currentGen == _privacyRefreshGeneration)
                {
                    progressBar.Visible = false;
                    lblStatus.Text = Lang.T("Status_DoneRefresh", "Status updated successfully.");
                }
            }
        }

        private async Task ExecutePrivacyTweaksAsync(bool disable)
        {
            this.Cursor = Cursors.WaitCursor;
            lblStatus.Text = disable ? Lang.T("Status_WaitActive", "Activating selected shields...") : Lang.T("Status_WaitDeactive", "Deactivating selected shields...");

            var checkedItems = lvPrivacy.CheckedItems.Cast<ListViewItem>().ToList();

            if (checkedItems.Count == 0)
            {
                MessageBox.Show(Lang.T("Msg_NoSelection", "No items selected!"), Lang.T("Title_Warning", "Warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.Cursor = Cursors.Default;
                return;
            }

            progressBar.Value = 0;
            progressBar.Maximum = checkedItems.Count;
            progressBar.Visible = true;

            try
            {
                if (disable && SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\PrivacyShield", "AutoSnapshot", 1) == 1)
                {
                    lblStatus.Text = Lang.T("Status_RestorePoint", "Creating Security System Restore Point (10-30 sec)...");
                    await Task.Run(() => {
                        SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command \"Checkpoint-Computer -Description 'PrivacyShield Futtatasa Elott' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction SilentlyContinue\"");
                    });
                }

                int count = 0;
                foreach (ListViewItem lvi in checkedItems)
                {
                    if (lvi.Tag is PrivacyItem pItem)
                    {
                        count++;
                        lblStatus.Text = $"[{count}/{checkedItems.Count}] " + Lang.T("Status_Modifying", "Modifying:") + $" {pItem.Name}...";
                        await Task.Run(() => {
                            try { pItem.ApplyFunction(disable); }
                            catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
                        });
                    }
                    if (progressBar.Value < progressBar.Maximum) progressBar.Value++;
                }
                lblStatus.Text = Lang.T("Status_OpDone", "Operation finished. Updating statuses...");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{Lang.T("Title_Error", "Error")}: {ex.Message}", Lang.T("Title_Error", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                await RefreshPrivacyStatusAsync();
                progressBar.Visible = false;
                this.Cursor = Cursors.Default;
                lblStatus.Text = Lang.T("Status_Ready", "Ready.");
                string msg = disable ? Lang.T("Msg_BlockDone", "Shields activated!") : Lang.T("Msg_EnableDone", "Shields deactivated.");
                MessageBox.Show(msg, Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private async Task ExecuteCleanupAsync()
        {
            var selectedItems = lvCleanup.Items.Cast<ListViewItem>().Where(i => i.Checked).ToList();

            if (selectedItems.Count == 0 || MessageBox.Show(Lang.T("Msg_CleanWarn", "Permanently delete traces?\n\nWARNING! This process may take SEVERAL MINUTES depending on selected items!\nThe process also removes deep system logs (USN, Shadow Copies).\n\nPlease close running programs and applications first!\nThey might close without prompting, causing unsaved data loss!\n\nAre you sure you want to start destruction?"), Lang.T("Title_Warning", "Warning"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            this.Cursor = Cursors.WaitCursor;
            lblStatus.Text = Lang.T("Status_AssessBefore", "Assessing status before deletion...");

            _cleanupCts = new CancellationTokenSource();
            var token = _cleanupCts.Token;
            btnStopClean.Enabled = true;
            btnStopClean.Text = Lang.T("Btn_Stop", "⏹️ STOP");

            progressBar.Style = ProgressBarStyle.Marquee;
            progressBar.Visible = true;

            long freeSpaceBefore = 0;
            try { freeSpaceBefore = new DriveInfo("C").AvailableFreeSpace; } catch { }
            var before = await CalculateDirtinessAsync();

            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.Minimum = 0;
            progressBar.Maximum = selectedItems.Count;
            progressBar.Value = 0;

            bool wasCancelled = false;

            foreach (var lvi in selectedItems)
            {
                if (token.IsCancellationRequested)
                {
                    wasCancelled = true;
                    break;
                }

                var item = (CleanupItem)lvi.Tag;
                lblStatus.Text = Lang.T("Status_Deleting", "Deleting:") + $" {item.Name}...";

                await Task.Run(() => { try { item.CleanAction(); } catch { } }, token);

                if (progressBar.Value < progressBar.Maximum) progressBar.Value++;
            }

            lblStatus.Text = wasCancelled ? Lang.T("Status_CleanCancel", "Cleanup aborted! Calculating final size...") : Lang.T("Status_CleanPost", "Calculating final size...");
            progressBar.Style = ProgressBarStyle.Marquee;

            long freeSpaceAfter = 0;
            try { freeSpaceAfter = new DriveInfo("C").AvailableFreeSpace; } catch { }
            var after = await CalculateDirtinessAsync();

            int filesDeleted = before.Item1 - after.Item1;
            if (filesDeleted < 0) filesDeleted = 0;

            long bytesFreedByDrive = freeSpaceAfter - freeSpaceBefore;
            long bytesFreedByScan = before.Item2 - after.Item2;

            long totalBytesFreed = Math.Max(bytesFreedByDrive, bytesFreedByScan);
            if (totalBytesFreed < 0) totalBytesFreed = 0;

            lblStatus.Text = wasCancelled ? Lang.T("Status_CancelReady", "Cleanup aborted. Ready.") : Lang.T("Status_CleanReady", "Cleanup finished. Ready.");
            progressBar.Visible = false;
            this.Cursor = Cursors.Default;

            btnStopClean.Enabled = false;
            btnStopClean.Text = Lang.T("Btn_Stop", "⏹️ STOP");
            if (_cleanupCts != null) { _cleanupCts.Dispose(); _cleanupCts = null; }

            StringBuilder report = new StringBuilder();
            report.AppendLine("===============================================================");
            if (wasCancelled)
                report.AppendLine("         ⚠️ MEGSEMMISÍTÉS MEGSZAKÍTVA (RÉSZLEGES)");
            else
                report.AppendLine("         💥 MEGSEMMISÍTÉS SIKERESEN BEFEJEZVE");
            report.AppendLine("===============================================================\n");
            report.AppendLine($"Törölt/Felülírt bizonyítékok és fájlok: ~ {filesDeleted} db");
            report.AppendLine($"Felszabadított lemezterület: ~ {SystemUtils.BytesToMB(totalBytesFreed)} MB");
            report.AppendLine("\n---------------------------------------------------------------");
            report.AppendLine("⚠️ FONTOS RENDSZER-FIGYELMEZTETÉS:");
            report.AppendLine("---------------------------------------------------------------");
            report.AppendLine("A Windows most 'amnéziás' állapotba került. Mivel a gyorsítótárak (Cache),");
            report.AppendLine("az ikonok, és a programindítási naplók (Prefetch) megsemmisültek, a gép");
            report.AppendLine("az elkövetkezendő percekben LASSABBAN REAGÁLHAT, amíg újra nem építi");
            report.AppendLine("a számára legszükségesebb alap-fájlokat a memóriában.\n");
            report.AppendLine("💡 JAVASLAT: Ha a gép furcsán viselkedik, az ikonok fehérek maradtak,");
            report.AppendLine("vagy a Windows Kereső nem talál semmit:");
            report.AppendLine("INDÍTSD ÚJRA A SZÁMÍTÓGÉPET a tiszta lapos kezdéshez!");

            Form rForm = new Form { Text = Lang.T("Title_CleanReport", "Cleanup Report"), Size = new Size(650, 420), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog };
            rForm.Controls.Add(new RichTextBox { Text = report.ToString(), Dock = DockStyle.Fill, Font = new Font("Consolas", 10), ReadOnly = true, BackColor = Color.Black, ForeColor = Color.Cyan });
            rForm.ShowDialog();
        }

        private async Task ExecuteBloatwareRemovalAsync()
        {
            var selectedItems = lvBloatware.Items.Cast<ListViewItem>().Where(i => i.Checked).ToList();
            if (selectedItems.Count == 0 || MessageBox.Show(Lang.T("Msg_BloatWarn", "Delete apps? This may take minutes!"), Lang.T("Title_Warning", "Warning"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            this.Cursor = Cursors.WaitCursor;
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.Minimum = 0;
            progressBar.Maximum = selectedItems.Count;
            progressBar.Value = 0;
            progressBar.Visible = true;

            foreach (var lvi in selectedItems)
            {
                var item = (BloatwareItem)lvi.Tag;
                lblStatus.Text = Lang.T("Status_Removing", "Removing:") + $" {item.Name}...";

                await Task.Run(() => {
                    if (item.IsWin32)
                        SystemUtils.RunProcess("powershell.exe", $"-NoProfile -Command \"$p=@('HKLM:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*','HKLM:\\Software\\Wow6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*','HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*'); Get-ItemProperty $p -ErrorAction SilentlyContinue | Where-Object {{$_.DisplayName -match '{item.SearchTerm}'}} | ForEach-Object {{ $u=$_.QuietUninstallString; if(-not $u){{ if($_.UninstallString -match 'msiexec') {{ $u=$_.UninstallString -replace '/I|/i', '/X' + ' /qn' }} else {{ $u=$_.UninstallString + ' /S' }} }}; if($u){{ Start-Process cmd -ArgumentList '/c', $u -NoNewWindow -Wait }} }}\"", 120000);
                    else SystemUtils.RunProcess("powershell.exe", $"-NoProfile -Command \"Get-AppxPackage *{item.SearchTerm}* | Remove-AppxPackage -AllUsers\"");
                });

                progressBar.Value++;
            }

            progressBar.Visible = false;
            lblStatus.Text = Lang.T("Status_DoneRefresh", "Status updated successfully.");
            this.Cursor = Cursors.Default;
            foreach (var lvi in selectedItems) lvi.Checked = false;
            MessageBox.Show(Lang.T("Msg_BloatDone", "Selected apps removed!"), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task RunForensicAuditAsync()
        {
            this.Cursor = Cursors.WaitCursor;
            lblStatus.Text = Lang.T("Status_AuditRun", "Deep cyber-reconnaissance and file analysis in progress...");
            progressBar.Style = ProgressBarStyle.Marquee;
            progressBar.Visible = true;

            StringBuilder report = new StringBuilder();
            report.AppendLine("========================================================================");
            report.AppendLine("         🕵️ ULTIMATE FORENSIC AUDIT (RÉSZLETES BIZONYÍTÉK LISTA)");
            report.AppendLine("========================================================================\n");

            await Task.Run(() => {
                long totalSize = 0;
                int totalFiles = 0;
                int totalReg = 0;

                Action<Tuple<int, long>> aggregate = (t) => { totalFiles += t.Item1; totalSize += t.Item2; };

                Func<string, string, string> getTopFiles = (path, pattern) => {
                    try
                    {
                        if (!Directory.Exists(path)) return "";
                        var files = Directory.GetFiles(path, pattern, SearchOption.TopDirectoryOnly);
                        if (files.Length == 0) return "";
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine("   ├─ MEGTALÁLT BIZONYÍTÉK PÉLDÁK:");
                        foreach (var f in files.Take(4)) sb.AppendLine($"   │    - {Path.GetFileName(f)}");
                        if (files.Length > 4) sb.AppendLine($"   │    - ... és további {files.Length - 4} fájl rejtőzik itt.");
                        return sb.ToString();
                    }
                    catch { return ""; }
                };

                Func<string, string, string> getTopRegs = (hive, path) => {
                    try
                    {
                        RegistryKey baseKey = hive == "HKCU" ? Microsoft.Win32.Registry.CurrentUser : Microsoft.Win32.Registry.LocalMachine;
                        using (var key = baseKey.OpenSubKey(path, false))
                        {
                            if (key != null)
                            {
                                var vals = key.GetValueNames();
                                var subs = key.GetSubKeyNames();
                                if (vals.Length == 0 && subs.Length == 0) return "";
                                StringBuilder sb = new StringBuilder();
                                sb.AppendLine("   ├─ MEGTALÁLT BIZONYÍTÉK PÉLDÁK:");
                                foreach (var v in vals.Take(2)) sb.AppendLine($"   │    - [Bejegyzés] {v}");
                                foreach (var s in subs.Take(2)) sb.AppendLine($"   │    - [Azonosító] {s}");
                                int rem = vals.Length + subs.Length - (Math.Min(vals.Length, 2) + Math.Min(subs.Length, 2));
                                if (rem > 0) sb.AppendLine($"   │    - ... és további {rem} naplóbejegyzés.");
                                return sb.ToString();
                            }
                        }
                    }
                    catch { }
                    return "";
                };

                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string roamApp = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

                string thumbPath = Path.Combine(localApp, @"Microsoft\Windows\Explorer");
                var thumb = SystemUtils.ScanDirectory(thumbPath, "*cache*.db");
                aggregate(thumb);
                report.AppendLine("📸 1. KÉP- ÉS IKON GYORSÍTÓTÁR (Thumbcache)");
                report.AppendLine($"   ├─ Találat: {thumb.Item1} db fájl ({SystemUtils.BytesToMB(thumb.Item2)} MB)");
                report.Append(getTopFiles(thumbPath, "*cache*.db"));
                report.AppendLine($"   └─ Kockázat: KÖZEPES (Letörölt privát képek miniatűrjei)\n");

                string chromePath = Path.Combine(localApp, @"Google\Chrome\User Data\Default");
                string edgePath = Path.Combine(localApp, @"Microsoft\Edge\User Data\Default");
                string ffPath = Path.Combine(roamApp, @"Mozilla\Firefox\Profiles");
                var chrome = SystemUtils.ScanDirectory(chromePath, "*.*", true);
                var edge = SystemUtils.ScanDirectory(edgePath, "*.*", true);
                var ff = SystemUtils.ScanDirectory(ffPath, "*.*", true);
                aggregate(chrome); aggregate(edge); aggregate(ff);

                int brFiles = chrome.Item1 + edge.Item1 + ff.Item1;
                long brSize = chrome.Item2 + edge.Item2 + ff.Item2;

                report.AppendLine("🌐 2. BÖNGÉSZŐ NYOMOK (Chrome / Edge / Firefox)");
                report.AppendLine($"   ├─ Találat: {brFiles} db fájl ({SystemUtils.BytesToMB(brSize)} MB)");
                report.Append(getTopFiles(chromePath, "History*"));
                report.AppendLine($"   └─ Kockázat: MAGAS (Teljes webes profil, keresési szokások)\n");

                int ua = SystemUtils.CountRegistryEntries("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist");
                int run = SystemUtils.CountRegistryEntries("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\RunMRU");
                int bam = SystemUtils.CountRegistryEntries("HKLM", @"SYSTEM\CurrentControlSet\Services\bam\State\UserSettings");
                totalReg += (ua + run + bam);
                report.AppendLine("🚀 3. PROGRAMINDÍTÁSI NAPLÓK (Registry BAM / UserAssist)");
                report.AppendLine($"   ├─ Találat: {ua + run + bam} db rejtett Registry bejegyzés");
                report.Append(getTopRegs("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist\{CEBFF5CD-ACE2-4F4F-9178-9926F41749EA}\Count"));
                report.AppendLine($"   └─ Kockázat: MAGAS (Másodpercre pontos napló minden megnyitott programról)\n");

                var pf = SystemUtils.ScanDirectory(@"C:\Windows\Prefetch", "*.pf");
                aggregate(pf);
                report.AppendLine("⏱️ 4. INDÍTÁSI IDŐVONAL (Prefetch)");
                report.AppendLine($"   ├─ Találat: {pf.Item1} db fájl ({SystemUtils.BytesToMB(pf.Item2)} MB)");
                report.Append(getTopFiles(@"C:\Windows\Prefetch", "*.pf"));
                report.AppendLine($"   └─ Kockázat: KÖZEPES (Fájlok és programok összekapcsolása memóriaszinten)\n");

                int usb = SystemUtils.CountRegistryEntries("HKLM", @"SYSTEM\CurrentControlSet\Enum\USBSTOR");
                totalReg += usb;
                report.AppendLine("💾 5. HARDVERES BIZONYÍTÉKOK (Bedugott USB/Pendrive)");
                report.AppendLine($"   ├─ Találat: {usb} db beégetett hardveres azonosító");
                report.Append(getTopRegs("HKLM", @"SYSTEM\CurrentControlSet\Enum\USBSTOR"));
                report.AppendLine($"   └─ Kockázat: MAGAS (Minden valaha gépbe dugott eszköz sorozatszáma és ideje)\n");

                int bags = SystemUtils.CountRegistryEntries("HKCU", @"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\BagMRU");
                totalReg += bags;
                report.AppendLine("📁 6. MAPPAELŐZMÉNYEK ÉS LÁTHATÓSÁG (ShellBags)");
                report.AppendLine($"   ├─ Találat: {bags} db megnyitott mappa nyoma");
                report.Append(getTopRegs("HKCU", @"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\BagMRU"));
                report.AppendLine($"   └─ Kockázat: KÖZEPES (Letörölt, vagy titkosított pendrive-ok mappanevei)\n");

                string tmp1 = Path.GetTempPath();
                string tmp2 = @"C:\Windows\Temp";
                var t1 = SystemUtils.ScanDirectory(tmp1);
                var t2 = SystemUtils.ScanDirectory(tmp2);
                aggregate(t1); aggregate(t2);
                report.AppendLine("🗑️ 7. IDEIGLENES RENDSZERFÁJLOK ÉS SZEMÉT (Temp)");
                report.AppendLine($"   ├─ Találat: {t1.Item1 + t2.Item1} db fájl ({SystemUtils.BytesToMB(t1.Item2 + t2.Item2)} MB)");
                report.Append(getTopFiles(tmp1, "*.*"));
                report.AppendLine($"   └─ Kockázat: ALACSONY (Sok helyet foglal és visszamaradt adatokat tartalmazhat)\n");

                var evtx = SystemUtils.ScanDirectory(@"C:\Windows\System32\winevt\Logs", "*.evtx");
                aggregate(evtx);
                report.AppendLine("📓 8. WINDOWS ESEMÉNYNAPLÓK (Feketedobozok)");
                report.AppendLine($"   ├─ Találat: {evtx.Item1} db naplófájl ({SystemUtils.BytesToMB(evtx.Item2)} MB)");
                report.Append(getTopFiles(@"C:\Windows\System32\winevt\Logs", "*.evtx"));
                report.AppendLine($"   └─ Kockázat: MAGAS (Hálózati belépések, RDP hozzáférések naplója)\n");

                var d1 = SystemUtils.ScanDirectory(@"C:\Windows\Minidump");
                var d2 = SystemUtils.ScanDirectory(Path.Combine(localApp, @"CrashDumps"));
                var wer = SystemUtils.ScanDirectory(@"C:\ProgramData\Microsoft\Windows\WER\ReportArchive");
                aggregate(d1); aggregate(d2); aggregate(wer);
                report.AppendLine("💀 9. RENDSZERÖSSZEOMLÁSOK (RAM Képek és WER)");
                report.AppendLine($"   ├─ Találat: {d1.Item1 + d2.Item1 + wer.Item1} db memórialenyomat/hiba mappa");
                report.Append(getTopFiles(@"C:\Windows\Minidump", "*.dmp"));
                report.AppendLine($"   └─ Kockázat: KRITIKUS (Nyílt szöveges jelszavakat és memóriaképeket tartalmazhat)\n");

                string srumPath = @"C:\Windows\System32\sru";
                var srum = SystemUtils.ScanDirectory(srumPath);
                aggregate(srum);
                report.AppendLine("📡 10. SRUM HÁLÓZATI FORGALOM ANALITIKA");
                report.AppendLine($"   ├─ Találat: {srum.Item1} db adatbázis ({SystemUtils.BytesToMB(srum.Item2)} MB)");
                report.Append(getTopFiles(srumPath, "*.*"));
                report.AppendLine($"   └─ Kockázat: MAGAS (Minden elküldött/fogadott bájt részletes naplója)\n");

                string discordPath = Path.Combine(roamApp, @"discord\Cache");
                string viberPath = Path.Combine(localApp, @"ViberPC\data\Cache");
                var discord = SystemUtils.ScanDirectory(discordPath);
                var viber = SystemUtils.ScanDirectory(viberPath);
                aggregate(discord); aggregate(viber);
                report.AppendLine("💬 11. CHAT ALKALMAZÁSOK GYORSÍTÓTÁRA (Discord, Viber)");
                report.AppendLine($"   ├─ Találat: {discord.Item1 + viber.Item1} db fájl ({SystemUtils.BytesToMB(discord.Item2 + viber.Item2)} MB)");
                report.Append(getTopFiles(discordPath, "*.*"));
                report.AppendLine($"   └─ Kockázat: MAGAS (Megtekintett/törölt képek, titkosítatlan üzenet-töredékek)\n");

                string recallPath = Path.Combine(localApp, @"CoreAIPlatform\Recorder");
                string copilotPath = Path.Combine(localApp, @"Microsoft\Edge\User Data\Default\ExtractedStorage");
                var recall = SystemUtils.ScanDirectory(recallPath);
                var copilot = SystemUtils.ScanDirectory(copilotPath);
                aggregate(recall); aggregate(copilot);
                report.AppendLine("🤖 12. MESTERSÉGES INTELLIGENCIA (Recall & Copilot)");
                report.AppendLine($"   ├─ Találat: {recall.Item1 + copilot.Item1} db AI fájl/fotó ({SystemUtils.BytesToMB(recall.Item2 + copilot.Item2)} MB)");
                report.Append(getTopFiles(recallPath, "*.*"));
                report.AppendLine($"   └─ Kockázat: KRITIKUS (A számítógép használatának folyamatos felhős pillanatképei)\n");

                string clipPath = Path.Combine(localApp, @"Microsoft\Windows\Clipboard");
                var clip = SystemUtils.ScanDirectory(clipPath);
                aggregate(clip);
                report.AppendLine("📋 13. VÁGÓLAP ELŐZMÉNYEK (Win+V)");
                report.AppendLine($"   ├─ Találat: {clip.Item1} db mentett tétel ({SystemUtils.BytesToMB(clip.Item2)} MB)");
                report.Append(getTopFiles(clipPath, "*.*"));
                report.AppendLine($"   └─ Kockázat: KRITIKUS (Korábban másolt jelszavak, bankkártya adatok)\n");

                string winBtPath = @"C:\$Windows.~BT";
                string winWsPath = @"C:\$Windows.~WS";
                var winBt = SystemUtils.ScanDirectory(winBtPath, "*.*", true);
                var winWs = SystemUtils.ScanDirectory(winWsPath, "*.*", true);
                aggregate(winBt); aggregate(winWs);
                report.AppendLine("🔄 14. WINDOWS UPDATE REJTETT SZEMÉT");
                report.AppendLine($"   ├─ Találat: {winBt.Item1 + winWs.Item1} db fájl ({SystemUtils.BytesToMB(winBt.Item2 + winWs.Item2)} MB)");
                report.AppendLine($"   └─ Kockázat: ALACSONY (Viszont rengeteg lemezterületet emészt fel)\n");

                int rdp1 = SystemUtils.CountRegistryEntries("HKCU", @"Software\Microsoft\Terminal Server Client\Default");
                int rdp2 = SystemUtils.CountRegistryEntries("HKCU", @"Software\Microsoft\Terminal Server Client\Servers");
                string fwPath = @"C:\Windows\System32\LogFiles\Firewall";
                var fwLog = SystemUtils.ScanDirectory(fwPath, "pfirewall*.log");
                totalReg += (rdp1 + rdp2);
                aggregate(fwLog);
                report.AppendLine("🌍 15. TÁVOLI ASZTAL (RDP) ÉS TŰZFAL NYOMOK");
                report.AppendLine($"   ├─ Találat: {rdp1 + rdp2} db távoli IP a Registryben | {fwLog.Item1} db Tűzfal naplófájl");
                report.Append(getTopRegs("HKCU", @"Software\Microsoft\Terminal Server Client\Servers"));
                report.AppendLine($"   └─ Kockázat: MAGAS (Külső kapcsolatok és kommunikáló IP címek listája)\n");

                string notifPath = Path.Combine(localApp, @"Microsoft\Windows\Notifications");
                var notif = SystemUtils.ScanDirectory(notifPath, "*.db");
                aggregate(notif);
                report.AppendLine("🔔 16. MŰVELETKÖZPONT (Felugró Értesítések Adatbázisa)");
                report.AppendLine($"   ├─ Találat: {notif.Item1} db fájl ({SystemUtils.BytesToMB(notif.Item2)} MB)");
                report.Append(getTopFiles(notifPath, "*.db"));
                report.AppendLine($"   └─ Kockázat: MAGAS (Felugró chatek, e-mailek szövege teljes egészében mentve)\n");

                string crypt1Path = Path.Combine(localApp, @"Microsoft\CryptnetUrlCache");
                string crypt2Path = Path.Combine(roamApp, @"Microsoft\CryptnetUrlCache");
                var crypt1 = SystemUtils.ScanDirectory(crypt1Path);
                var crypt2 = SystemUtils.ScanDirectory(crypt2Path);
                aggregate(crypt1); aggregate(crypt2);
                report.AppendLine("🔐 17. SSL TANÚSÍTVÁNY ÉS KRIPTO GYORSÍTÓTÁR");
                report.AppendLine($"   ├─ Találat: {crypt1.Item1 + crypt2.Item1} db naplófájl ({SystemUtils.BytesToMB(crypt1.Item2 + crypt2.Item2)} MB)");
                report.Append(getTopFiles(crypt1Path, "*.*"));
                report.AppendLine($"   └─ Kockázat: KÖZEPES (Felfedi, milyen biztonságos HTTPS oldalakat látogattál)\n");

                string wordPath = Path.Combine(roamApp, @"Microsoft\Word");
                string excelPath = Path.Combine(roamApp, @"Microsoft\Excel");
                string uproofPath = Path.Combine(roamApp, @"Microsoft\UProof");
                string outPath1 = Path.Combine(localApp, @"Microsoft\Windows\INetCache\Content.Outlook");
                string outPath2 = Path.Combine(localApp, @"Microsoft\Windows\Temporary Internet Files\Content.Outlook");

                var wordAsd = SystemUtils.ScanDirectory(wordPath, "*.asd");
                var excelXlsb = SystemUtils.ScanDirectory(excelPath, "*.xlsb");
                var dicFiles = SystemUtils.ScanDirectory(uproofPath, "*.dic");
                var outFiles1 = SystemUtils.ScanDirectory(outPath1, "*.*", true);
                var outFiles2 = SystemUtils.ScanDirectory(outPath2, "*.*", true);

                aggregate(wordAsd); aggregate(excelXlsb); aggregate(dicFiles); aggregate(outFiles1); aggregate(outFiles2);

                int officeTotalFiles = wordAsd.Item1 + excelXlsb.Item1 + dicFiles.Item1 + outFiles1.Item1 + outFiles2.Item1;
                long officeTotalSize = wordAsd.Item2 + excelXlsb.Item2 + dicFiles.Item2 + outFiles1.Item2 + outFiles2.Item2;

                report.AppendLine("📄 18. MS OFFICE REJTETT MARADVÁNYOK (Bizalmas adatok)");
                report.AppendLine($"   ├─ Találat: {officeTotalFiles} db fájl ({SystemUtils.BytesToMB(officeTotalSize)} MB)\n");

                if (outFiles1.Item1 > 0) report.Append(getTopFiles(outPath1, "*.*"));
                else if (outFiles2.Item1 > 0) report.Append(getTopFiles(outPath2, "*.*"));
                else if (wordAsd.Item1 > 0) report.Append(getTopFiles(wordPath, "*.asd"));
                else if (excelXlsb.Item1 > 0) report.Append(getTopFiles(excelPath, "*.xlsb"));
                else if (dicFiles.Item1 > 0) report.Append(getTopFiles(uproofPath, "*.dic"));

                string crash1 = Path.Combine(localApp, @"Google\Chrome\User Data\Crashpad");
                string crash2 = Path.Combine(localApp, @"Microsoft\Edge\User Data\Crashpad");
                string intelPath = @"C:\ProgramData\Intel\Telemetry";
                string updPath = @"C:\ProgramData\Google\Update\Log";

                var c1 = SystemUtils.ScanDirectory(crash1, "*.*", true);
                var c2 = SystemUtils.ScanDirectory(crash2, "*.*", true);
                var intel = SystemUtils.ScanDirectory(intelPath, "*.*", true);
                var upd = SystemUtils.ScanDirectory(updPath, "*.log", true);

                aggregate(c1); aggregate(c2); aggregate(intel); aggregate(upd);

                int extraFiles = c1.Item1 + c2.Item1 + intel.Item1 + upd.Item1;
                long extraSize = c1.Item2 + c2.Item2 + intel.Item2 + upd.Item2;

                report.AppendLine("🕵️ 19. BÖNGÉSZŐ FEKETEDOBOZOK ÉS HARDVER TELEMETRIA");
                report.AppendLine($"   ├─ Találat: {extraFiles} db fájl ({SystemUtils.BytesToMB(extraSize)} MB)");

                if (c1.Item1 > 0) report.Append(getTopFiles(crash1, "*.*"));
                else if (intel.Item1 > 0) report.Append(getTopFiles(intelPath, "*.*"));
                else if (upd.Item1 > 0) report.Append(getTopFiles(updPath, "*.log"));

                report.AppendLine($"   └─ Kockázat: KÖZEPES (Összeomlási memóriaképek és napi driver logok)\n");

                report.AppendLine("========================================================================");
                report.AppendLine($"  ÖSSZESÍTŐ STATISZTIKA (AZONNALI TÖRLÉS JAVASOLT!):");
                report.AppendLine($"  ▶ Fájl szintű bizonyítékok:  ~ {totalFiles} db");
                report.AppendLine($"  ▶ Registry bizonyítékok:     ~ {totalReg} db kulcs/érték");
                report.AppendLine($"  ▶ Felszabadítható hely:      ~ {SystemUtils.BytesToMB(totalSize)} MB");
                report.AppendLine("========================================================================");
            });

            this.Cursor = Cursors.Default;
            progressBar.Visible = false;
            lblStatus.Text = Lang.T("Status_AuditDone", "Audit finished. Select items to destroy!");

            Form rForm = new Form { Text = Lang.T("Title_AuditReport", "Ultimate Forensic Audit Eredmények"), Size = new Size(850, 750), StartPosition = FormStartPosition.CenterParent };
            rForm.Controls.Add(new RichTextBox { Text = report.ToString(), Dock = DockStyle.Fill, Font = new Font("Consolas", 10, FontStyle.Bold), ReadOnly = true, BackColor = Color.FromArgb(10, 10, 10), ForeColor = Color.Cyan });
            rForm.ShowDialog();
        }

        private async Task ExecuteExifStripAsync()
        {
            if (lstExif.Items.Count == 0) return;
            this.Cursor = Cursors.WaitCursor; lblStatus.Text = Lang.T("Status_ExifRun", "Cleaning metadata and spoofing dates...");

            await Task.Run(() => {
                DateTime stealthDate = File.GetCreationTime(@"C:\Windows\explorer.exe");
                DateTime stealthWriteDate = File.GetLastWriteTime(@"C:\Windows\explorer.exe");

                foreach (string file in lstExif.Items)
                {
                    try
                    {
                        string ext = Path.GetExtension(file).ToLower();
                        if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp")
                        {
                            string t = file + ".tmp";
                            using (Image orig = Image.FromFile(file)) using (Bitmap bmp = new Bitmap(orig.Width, orig.Height))
                            {
                                bmp.SetResolution(orig.HorizontalResolution, orig.VerticalResolution);
                                using (Graphics g = Graphics.FromImage(bmp)) g.DrawImage(orig, 0, 0, orig.Width, orig.Height);
                                bmp.Save(t, orig.RawFormat);
                            }
                            File.Delete(file); File.Move(t, file);
                        }

                        File.SetCreationTime(file, stealthDate);
                        File.SetLastWriteTime(file, stealthWriteDate);
                        File.SetLastAccessTime(file, stealthDate);
                    }
                    catch { }
                }
            });
            lstExif.Items.Clear(); lblStatus.Text = Lang.T("Status_Ready", "Ready."); this.Cursor = Cursors.Default;
            MessageBox.Show(Lang.T("Msg_ExifDone", "Metadata erased and dates successfully spoofed!"), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task ExecuteShredderAsync()
        {
            if (string.IsNullOrWhiteSpace(txtShredPath.Text) || !Directory.Exists(txtShredPath.Text)) return;

            if (SystemUtils.IsDriveSSD(txtShredPath.Text))
            {
                MessageBox.Show(Lang.T("Msg_SsdWarn", "SSD DRIVE DETECTED!\n\nDue to Wear Leveling, traditional shredding damages SSD cells and reduces lifespan!\n\nFor hardware protection, this feature is disabled on this drive."), Lang.T("Title_SsdWarn", "Security Block"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (MessageBox.Show(Lang.T("Msg_ShredConfirm", "Target: ") + txtShredPath.Text + Lang.T("Msg_ShredConfirm2", "\nDestroy it?"), Lang.T("Title_Confirm", "Confirm"), MessageBoxButtons.YesNo, MessageBoxIcon.Stop) != DialogResult.Yes) return;
            btnShred.Enabled = false; this.Cursor = Cursors.WaitCursor; lblStatus.Text = Lang.T("Status_Shredding", "Military shredding in progress...");
            await Task.Run(() => SystemUtils.SecureDeleteDirectory(txtShredPath.Text));
            txtShredPath.Text = ""; btnShred.Enabled = true; this.Cursor = Cursors.Default; lblStatus.Text = Lang.T("Status_Ready", "Ready."); MessageBox.Show(Lang.T("Msg_ShredDone", "Destroyed!"), Lang.T("Title_Success", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LoadCheckboxStates()
        {
            string configPath = Path.Combine(Application.StartupPath, "settings.txt");

            if (!File.Exists(configPath))
            {
                SaveCheckboxStates();
                return;
            }

            var lines = File.ReadAllLines(configPath);
            var config = new Dictionary<string, bool>();
            string currentSection = "";

            foreach (var line in lines)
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

            Action<ListView, string> apply = (lv, section) => {
                foreach (ListViewItem item in lv.Items)
                {
                    if (config.TryGetValue(section + "_" + item.Text, out bool isChecked))
                    {
                        item.Checked = isChecked;
                    }
                }
            };

            apply(lvPrivacy, "Privacy_Tiltasok");
            apply(lvCleanup, "Cleanup_Torlesek");
            apply(lvBloatware, "Bloatware_Appok");
        }

        private void SaveCheckboxStates()
        {
            string configPath = Path.Combine(Application.StartupPath, "settings.txt");
            List<string> lines = new List<string>();

            Action<ListView, string> save = (lv, section) => {
                lines.Add($"[{section}]");
                foreach (ListViewItem item in lv.Items)
                {
                    lines.Add($"{item.Text}={item.Checked}");
                }
                lines.Add("");
            };

            save(lvPrivacy, "Privacy_Tiltasok");
            save(lvCleanup, "Cleanup_Torlesek");
            save(lvBloatware, "Bloatware_Appok");

            File.WriteAllLines(configPath, lines);
        }

        private void ApplyDarkTheme(Control parent)
        {
            this.BackColor = Color.FromArgb(20, 20, 20);
            this.ForeColor = Color.LimeGreen;

            foreach (Control c in parent.Controls)
            {
                if (c is TabControl tc)
                {
                    tc.BackColor = Color.FromArgb(30, 30, 30);
                    foreach (TabPage tp in tc.TabPages)
                    {
                        tp.BackColor = Color.FromArgb(25, 25, 25);
                        tp.ForeColor = Color.LimeGreen;
                        ApplyDarkTheme(tp);
                    }
                }
                else if (c is ListView lv)
                {
                    lv.BackColor = Color.FromArgb(30, 30, 30);
                    lv.ForeColor = Color.Cyan;
                    lv.GridLines = true;
                }
                else if (c is Button btn)
                {
                    btn.FlatStyle = FlatStyle.Flat;

                    if (btn.BackColor == SystemColors.Control || btn.BackColor == Control.DefaultBackColor)
                    {
                        btn.BackColor = Color.FromArgb(45, 45, 45);
                        btn.ForeColor = Color.White;
                        btn.FlatAppearance.BorderColor = Color.LimeGreen;
                        btn.FlatAppearance.BorderSize = 1;
                    }
                    else
                    {
                        btn.FlatAppearance.BorderSize = 0;
                        int brightness = (int)(btn.BackColor.R * 0.299 + btn.BackColor.G * 0.587 + btn.BackColor.B * 0.114);

                        if (brightness > 130)
                        {
                            btn.ForeColor = Color.Black;
                        }
                        else
                        {
                            btn.ForeColor = Color.White;
                        }
                    }
                }
                else if (c is TextBox tb)
                {
                    tb.BackColor = Color.FromArgb(40, 40, 40);
                    tb.ForeColor = Color.Yellow;
                    tb.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (c is ListBox lb)
                {
                    lb.BackColor = Color.FromArgb(30, 30, 30);
                    lb.ForeColor = Color.LimeGreen;
                }
                else if (c is Label lbl)
                {
                    if (lbl.ForeColor == Color.DarkBlue || lbl.ForeColor == Color.DarkRed)
                        lbl.ForeColor = Color.LightSkyBlue;
                }
                else if (c is CheckBox chk)
                {
                    chk.ForeColor = Color.Yellow;
                }
                else if (c is RichTextBox rtb)
                {
                    if (rtb.BackColor == SystemColors.Control || rtb.BackColor == SystemColors.Window)
                    {
                        rtb.BackColor = Color.FromArgb(30, 30, 30);
                        rtb.ForeColor = Color.Cyan;
                    }
                }

                if (c.HasChildren) ApplyDarkTheme(c);
            }

            lblStatus.ForeColor = Color.Orange;
        }

        private async Task ShowRestorePointsAsync()
        {
            this.Cursor = Cursors.WaitCursor;
            lblStatus.Text = Lang.T("Status_RestoreGet", "Fetching system restore points...");
            progressBar.Style = ProgressBarStyle.Marquee;
            progressBar.Visible = true;

            string points = await Task.Run(() => SystemUtils.GetRestorePoints());

            this.Cursor = Cursors.Default;
            progressBar.Visible = false;
            lblStatus.Text = Lang.T("Status_Ready", "Ready.");

            Form pForm = new Form { Text = Lang.T("Title_RestorePanel", "System Restore Control Panel"), Size = new Size(700, 500), StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(20, 20, 20) };

            RichTextBox rtb = new RichTextBox { Text = points, Dock = DockStyle.Top, Height = 320, BackColor = Color.Black, ForeColor = Color.LimeGreen, Font = new Font("Consolas", 10), ReadOnly = true };

            Button btnLaunch = new Button { Text = Lang.T("Btn_RestoreLaunch", "🚀 START SYSTEM RESTORE"), Dock = DockStyle.Bottom, Height = 80, BackColor = Color.DarkRed, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold) };

            btnLaunch.Click += (s, e) => {
                var confirm = MessageBox.Show(
                    Lang.T("Msg_RestoreWarn", "ARE YOU SURE YOU WANT TO START SYSTEM RESTORE?\n\n⚠️ Cannot be undone once started!\n⚠️ Computer will restart automatically!\n⚠️ Ensure unsaved work is saved!"),
                    Lang.T("Title_FinalConfirm", "FINAL CONFIRMATION"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (confirm == DialogResult.Yes)
                {
                    SystemUtils.LaunchSystemRestore();
                    pForm.Close();
                }
            };

            pForm.Controls.Add(rtb);
            pForm.Controls.Add(btnLaunch);
            pForm.ShowDialog();
        }

        private async Task RefreshExtraShieldStatusAsync()
        {
            this.Cursor = Cursors.WaitCursor;
            lblStatus.Text = Lang.T("Status_HwCheck", "Checking hardware status...");

            bool camDisabled = await Task.Run(() => SystemUtils.GetPnpDeviceDisabled("Camera,Image"));
            btnCamOff.Text = camDisabled ? Lang.T("Btn_CamBlocked", "🚫 CAMERA: BLOCKED") : Lang.T("Btn_CamOff", "🚫 BLOCK CAMERA");
            btnCamOff.BackColor = camDisabled ? Color.Black : Color.IndianRed;

            bool micDisabled = await Task.Run(() => SystemUtils.GetPnpDeviceDisabled("AudioEndpoint", "Microphone|Mikrofon|Mic"));
            btnMicOff.Text = micDisabled ? Lang.T("Btn_MicBlocked", "🎤 MIC: BLOCKED") : Lang.T("Btn_MicOff", "🎤 BLOCK MIC");
            btnMicOff.BackColor = micDisabled ? Color.Black : Color.IndianRed;

            bool btDisabled = await Task.Run(() => SystemUtils.GetPnpDeviceDisabled("Bluetooth"));
            btnBTOff.Text = btDisabled ? Lang.T("Btn_BTBlocked", "📻 BLUETOOTH: BLOCKED") : Lang.T("Btn_BTOff", "📻 BLOCK BLUETOOTH");
            btnBTOff.BackColor = btDisabled ? Color.Black : Color.IndianRed;

            bool usbDisabled = await Task.Run(() => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\USBSTOR", "Start", 4) == 1);
            btnUsbOff.Text = usbDisabled ? Lang.T("Btn_UsbBlocked", "💾 USB PORT: LOCKED") : Lang.T("Btn_UsbOff", "💾 BLOCK USB DRIVE");
            btnUsbOff.BackColor = usbDisabled ? Color.Black : Color.Firebrick;

            bool wuDisabled = await Task.Run(() => SystemUtils.GetServiceDisabled("wuauserv"));
            btnWuOff.Text = wuDisabled ? Lang.T("Btn_WuBlocked", "🛑 UPDATE: BLOCKED") : Lang.T("Btn_WuOff", "🛑 BLOCK UPDATE");
            btnWuOff.BackColor = wuDisabled ? Color.Black : Color.DarkRed;

            bool rdpDisabled = await Task.Run(() => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections", 1) == 1);
            btnRDPOff.Text = rdpDisabled ? Lang.T("Btn_RdpBlocked", "💻 RDP: BLOCKED") : Lang.T("Btn_RdpOff", "🛑 BLOCK RDP");
            btnRDPOff.BackColor = rdpDisabled ? Color.Black : Color.DarkRed;

            bool defDisabled = await Task.Run(() => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender", "DisableAntiSpyware", 1) == 1);
            btnDefOff.Text = defDisabled ? Lang.T("Btn_DefBlocked", "🛡️ DEFENDER: DISABLED") : Lang.T("Btn_DefOff", "🛑 BLOCK DEFENDER");
            btnDefOff.BackColor = defDisabled ? Color.Black : Color.DarkRed;

            lblStatus.Text = Lang.T("Status_HwDone", "Hardware status updated.");
            this.Cursor = Cursors.Default;
        }
    }
}