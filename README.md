# 🛡️ Ultimate Privacy & Forensic Shield v27.1

An advanced, kernel-level Windows privacy optimization and digital forensic evidence destruction suite. Designed to physically block data collection, enforce network stealth, and permanently wipe historical usage traces.

⚠️ **STRICTLY FOR PRIVATE / HOME USE ONLY!** Do not run this software in a corporate environment (Active Directory, EDR/SOC monitored networks). It will sever network connections, overwrite GPOs, and trigger severe security alerts.

---

## 🔥 Core Capabilities

Think of your Windows PC as a glass house where telemetry services constantly monitor your activity. This suite pulls down the blinds and installs a vault door. 

* **Proactive Privacy:** Blocks future telemetry, audio/video data leakage, and keystroke logging at the Registry and firewall level.
* **Forensic Clean-up:** Acts as an anti-forensic tool to permanently destroy deep system logs ("black boxes"), File Explorer histories, and offline tracking databases.
* **Hardware Kill-Switches:** Disconnects your microphone, webcam, and USB ports purely via software, preventing malware or unauthorized entities from activating them.
* **Network Stealth:** Generates dynamic MAC addresses, spoofs OS fingerprints (TTL), and provides an instant "Session Guillotine" to cut off all live connections.

---

## 📑 Feature Modules (Tab by Tab)

### 1. Privacy (Ghost Mode)
Disables Windows diagnostics, Cortana, AI features (Recall/Copilot), advertising IDs, and SmartScreen. Includes an automated **Watchdog** feature that silently restores your privacy blocks if a Windows Update attempts to turn them back on.

### 2. Cleanup (Forensic)
Permanently wipes temporary files, deep Windows Event Logs (evtx), USN Journals, ShellBags, memory dumps (CrashDumps), and browser databases. 

### 3. Stealth (Anonymity)
* **Dynamic MAC Spoofer:** Automatically changes your physical Wi-Fi ID every X minutes.
* **OS Fingerprint Spoofing:** Change your TTL to mimic a Linux/Android device to evade router-level OS profiling.
* **Session Guillotine:** A panic button that aggressively resets your network adapter, killing all active sessions instantly.

### 4. Bloatware & Exif Eraser
* Scans and ruthlessly uninstalls pre-packaged Windows bloatware and OEM adware via PowerShell.
* Strips hidden GPS and camera metadata (EXIF) from your photos and utilizes "Time Stomping" to spoof file creation dates.

### 5. File Shredder & Free Space Wiper
* Permanently destroys selected folders beyond recovery.
* **Intelligent Free Space Wiper:** Uses hardware `ReTrim` commands for SSDs (saving disk lifespan) and military-grade overwriting for HDDs.

### 6. Hardware & Update Shield
Kernel-level blocking of physical devices (Mic, Cam, Bluetooth, USB Storage) and core services like Windows Update, Windows Defender, and Remote Desktop (RDP).

---

## 🚀 Installation & Usage

1. Go to the [Releases](../../releases) tab on the right.
2. Download the latest `UltimatePrivacyShield.zip` and extract it.
3. **Right-click the `.exe` file and select "Run as Administrator".** (The program cannot access kernel services or deep registry keys without admin rights).
4. **Important:** Read the in-app guidelines. Always run a Forensic Audit (Tab 2) to clear past traces *before* applying future privacy blocks (Tab 1).

*Note: The program supports English and Hungarian languages. You can switch the language at the bottom right corner of the application.*

---

## ⚠️ Important Disclaimers & False Positives

* **Antivirus Detections:** Because this tool forcefully modifies core Windows behaviors, disables Defender, and wipes system logs, it is highly likely that your Antivirus will flag it as a "HackTool" or "RiskWare". This is a **False Positive**. Add the executable to your exclusions.
* **System Instability:** Wiping Prefetch and deep caches will cause Windows to feel sluggish for the first few minutes after a reboot while it rebuilds its necessary cache. This is normal.
* **Liability:** This software is provided "as is", without warranty of any kind. The developer is not responsible for any data loss, operating system instability, or hardware malfunction resulting from the use of this tool. Use entirely at your own risk.

---
*Created by: Gyula Tajti*
