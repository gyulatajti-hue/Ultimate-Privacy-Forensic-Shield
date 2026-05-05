using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Microsoft.Win32;
using System.Windows.Forms;

namespace Telemetry
{
    public static class DataRepository
    {

        public static List<PrivacyItem> GetPrivacyItems()
        {
            return new List<PrivacyItem>
            {
                new PrivacyItem(Lang.T("P_Diag_Name", "Basic Telemetry (DiagTrack)"), Lang.T("P_Diag_Desc", "Disables system usage data sending in the Registry."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_AdId_Name", "Advertising ID (Ad ID)"), Lang.T("P_AdId_Desc", "Disables your unique identifier used by Windows for targeted ads profiling."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Cortana_Name", "Cortana & Voice Data"), Lang.T("P_Cortana_Desc", "Prevents voice data from being sent to the cloud and disables Cortana."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Timeline_Name", "Activity History (Timeline)"), Lang.T("P_Timeline_Desc", "Disables logging and cloud syncing of opened files and apps."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_Smart_Name", "SmartScreen & Defender Cloud"), Lang.T("P_Smart_Desc", "Disables web checking of apps and automatic sample submission."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableSmartScreen", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableSmartScreen", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", "SpynetReporting", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", "SubmitSamplesConsent", disable ? 2 : 1);
                    }),

                new PrivacyItem(Lang.T("P_Inv_Name", "Hardware Inventory"), Lang.T("P_Inv_Desc", "Prevents the system from listing your installed programs."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableInventory", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableInventory", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_Svc_Name", "Telemetry Services"), Lang.T("P_Svc_Desc", "Stops live data collection background services (DiagTrack etc.)."),
                    () => SystemUtils.CheckServicesStatus(), (disable) => SystemUtils.ApplyServiceTweaks(disable)),

                new PrivacyItem(Lang.T("P_CEIP_Name", "Scheduled Spy Tasks (CEIP)"), Lang.T("P_CEIP_Desc", "Disables early morning/idle data collection and hardware inventory Windows tasks."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\SQMClient\Windows", "CEIPEnable", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\SQMClient\Windows", "CEIPEnable", disable ? 0 : 1);
                        string[] tasks = {
                            @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
                            @"\Microsoft\Windows\Application Experience\ProgramDataUpdater",
                            @"\Microsoft\Windows\Application Experience\StartupAppTask",
                            @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
                            @"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip",
                            @"\Microsoft\Windows\Device Information\Device"
                        };
                        foreach(var t in tasks) { SystemUtils.RunProcess("schtasks", $"/change /tn \"{t}\" /{(disable ? "disable" : "enable")}"); }
                    }),

                new PrivacyItem(Lang.T("P_Recall_Name", "Windows Recall (AI Snapshots)"), Lang.T("P_Recall_Desc", "Completely disables AI-based screen logging and snapshot saving."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", disable ? 1 : 0);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Recall", "IsSnapshotAllowed", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_Typing_Name", "Typing Insights (AI)"), Lang.T("P_Typing_Desc", "Prevents Windows from analyzing your typing habits in the cloud."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Input\Settings", "InsightsEnabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Input\Settings", "InsightsEnabled", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_StartAi_Name", "Start Menu AI Recommendations"), Lang.T("P_StartAi_Desc", "Disables AI-generated file and app recommendations appearing in the Start menu."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_P2P_Name", "P2P Update Sharing"), Lang.T("P_P2P_Desc", "Disables your machine from sending updates to strangers on the internet."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config", "DODownloadMode", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config", "DODownloadMode", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_HwMeta_Name", "Hardware Metadata Retrieval"), Lang.T("P_HwMeta_Desc", "Prevents Windows from sending data about your connected devices."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Device Metadata", "PreventDeviceMetadataFromNetwork", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Device Metadata", "PreventDeviceMetadataFromNetwork", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_Ads_Name", "Tailored Experiences"), Lang.T("P_Ads_Desc", "Disables ads and 'experiences' based on diagnostic data."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_Spot_Name", "Windows Spotlight & Tips"), Lang.T("P_Spot_Desc", "Disables data-collecting images and ads on the lock screen."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\CloudContent", "DisableWindowsSpotlightFeatures", 1),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\CloudContent", "DisableWindowsSpotlightFeatures", disable ? 1 : 0);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\CloudContent", "DisableThirdPartySuggestions", disable ? 1 : 0);
                    }),

                new PrivacyItem(Lang.T("P_Feed_Name", "Unsolicited Feedback (SIUF)"), Lang.T("P_Feed_Desc", "Disables randomly popped up profiling questionnaires by the system."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_Scoobe_Name", "SCOOBE Marketing Screen"), Lang.T("P_Scoobe_Desc", "Disables the ad screen appearing when turning on the machine."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Dump_Name", "Error Reporting (Memory Dump)"), Lang.T("P_Dump_Desc", "Strictly forbids uploading memory dumps of crashing programs to the cloud."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_Speech_Name", "Online Speech Recognition"), Lang.T("P_Speech_Desc", "Prevents dictated voice data from being sent to Microsoft servers."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Find_Name", "Find My Device Tracking"), Lang.T("P_Find_Desc", "Disables 'Find My Device' which constantly sends your machine's location to the cloud."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\FindMyDevice", "AllowFindMyDevice", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\FindMyDevice", "AllowFindMyDevice", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Sync_Name", "Settings Synchronization"), Lang.T("P_Sync_Desc", "Prevents your passwords and Windows settings from being uploaded to your Microsoft Account."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\SettingSync", "DisableSettingSync", 2),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\SettingSync", "DisableSettingSync", disable ? 2 : 0)),

                new PrivacyItem(Lang.T("P_AppDiag_Name", "App Diagnostics"), Lang.T("P_AppDiag_Desc", "Prevents installed programs (e.g., FB) from seeing what other apps you use."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsAccessDiagnosticInfo", 2),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsAccessDiagnosticInfo", disable ? 2 : 0)),

                new PrivacyItem(Lang.T("P_Office_Name", "MS Office Telemetry"), Lang.T("P_Office_Desc", "Prevents data leakage from installed Office."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Common\Privacy", "SendAllTelemetry", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Common\Privacy", "SendAllTelemetry", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Common\Privacy", "DisableConnectedExperiences", disable ? 1 : 0);
                    }),

                new PrivacyItem(Lang.T("P_Phone_Name", "Phone Link"), Lang.T("P_Phone_Desc", "Disables background linking of Windows and your phone."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableMmx", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableMmx", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_EdgeSmart_Name", "Edge SmartScreen Web Filtering"), Lang.T("P_EdgeSmart_Desc", "Disables the Edge browser from sending every URL address to Microsoft."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "SmartScreenEnabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "SmartScreenEnabled", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_EdgeContext_Name", "Edge AI Context Reader"), Lang.T("P_EdgeContext_Desc", "Disables Windows AI from reading the contents of open browser tabs."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "CopilotCDPPageContext", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "CopilotCDPPageContext", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "DiscoverPageContextEnabled", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_PSR_Name", "Disable Problem Steps Recorder (PSR)"), Lang.T("P_PSR_Desc", "Disables hidden screenshot taking and click-logging at system level."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableUAR", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableUAR", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_AutoRun_Name", "Disable AutoRun / AutoPlay"), Lang.T("P_AutoRun_Desc", "Disables automatic launching of inserted USBs (BadUSB) at system level."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoDriveTypeAutoRun", 255),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoDriveTypeAutoRun", disable ? 255 : 145);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoDriveTypeAutoRun", disable ? 255 : 145);
                    }),

                new PrivacyItem(Lang.T("P_WifiSense_Name", "Wi-Fi Sense (Open networks)"), Lang.T("P_WifiSense_Desc", "Prevents the machine from automatically connecting to 'suggested' open Wi-Fi networks."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\WcmSvc\wifinetworkmanager\config", "AutoConnectAllowedOEM", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\WcmSvc\wifinetworkmanager\config", "AutoConnectAllowedOEM", disable ? 0 : 1)),

               new PrivacyItem(Lang.T("P_FwBlock_Name", "Hardcore Firewall Blocking"), Lang.T("P_FwBlock_Desc", "Blocks IPs of Microsoft diag/telemetry servers in Windows Firewall."),
                    () => SystemUtils.CheckFirewallRule("WinPrivacy_Telemetry_Block"),
                    (disable) => {
                        if (disable) {
                            SystemUtils.RunProcess("netsh", "advfirewall firewall add rule name=\"WinPrivacy_Telemetry_Block\" dir=out action=block remoteip=134.170.0.0/16,157.56.0.0/16,204.79.197.0/24,191.232.139.0/24");
                        } else {
                            SystemUtils.RunProcess("netsh", "advfirewall firewall delete rule name=\"WinPrivacy_Telemetry_Block\"");
                        }
                    }),

                new PrivacyItem(Lang.T("P_WaaS_Name", "Disable WaaSMedic (Self-Healing Spy)"), Lang.T("P_WaaS_Desc", "Prevents Windows from turning disabled telemetry back on behind your back."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc", "Start", 4),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc", "Start", disable ? 4 : 3)),

                new PrivacyItem(Lang.T("P_Bio_Name", "Biometrics and Windows Hello Telemetry"), Lang.T("P_Bio_Desc", "Prevents analysis of biometric (face, fingerprint) data in the cloud."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Biometrics", "Enabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Biometrics", "Enabled", disable ? 0 : 1)),

               new PrivacyItem(Lang.T("P_Task_Name", "Additional Diagnostic Schedules"), Lang.T("P_Task_Desc", "Kills hidden data collectors of AutoChk, Feedback, and Update Orchestrator."),
                    () => SystemUtils.CheckTaskDisabled(@"\Microsoft\Windows\Autochk\", "Proxy"),
                    (disable) => {
                        string[] tasks = {
                            @"\Microsoft\Windows\Autochk\Proxy",
                            @"\Microsoft\Windows\Feedback\Siuf\DmClient",
                            @"\Microsoft\Windows\SettingSync\BackgroundUploadTask",
                            @"\Microsoft\Windows\UpdateOrchestrator\ReportPolicies"
                        };
                        foreach(var t in tasks) { SystemUtils.RunProcess("schtasks", $"/change /tn \"{t}\" /{(disable ? "disable" : "enable")}"); }
                    }),

                new PrivacyItem(Lang.T("P_SysMain_Name", "Full Disable of Prefetcher and SysMain"), Lang.T("P_SysMain_Desc", "Prevents Windows from generating program launch logs (Prefetch) in the future."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnablePrefetcher", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnablePrefetcher", disable ? 0 : 3);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnableSuperfetch", disable ? 0 : 3);
                        SystemUtils.RunProcess("sc", $"config SysMain start= {(disable ? "disabled" : "auto")}");
                        if (disable) SystemUtils.RunProcess("cmd.exe", "/c net stop SysMain /y");
                    }),

                new PrivacyItem(Lang.T("P_PS_Name", "Disable PowerShell Telemetry"), Lang.T("P_PS_Desc", "Prevents PowerShell from sending usage data (command statistics) to Microsoft."),
                    () => {
                        string val = Environment.GetEnvironmentVariable("POWERSHELL_TELEMETRY_OPTOUT", EnvironmentVariableTarget.Machine);
                        return val == "1" ? 1 : 0;
                    },
                    (disable) => {
                        if (disable) Environment.SetEnvironmentVariable("POWERSHELL_TELEMETRY_OPTOUT", "1", EnvironmentVariableTarget.Machine);
                        else Environment.SetEnvironmentVariable("POWERSHELL_TELEMETRY_OPTOUT", null, EnvironmentVariableTarget.Machine);
                    }),

                new PrivacyItem(Lang.T("P_AppInst_Name", "Auto-Install of Unwanted Apps"), Lang.T("P_AppInst_Desc", "Prevents Windows from downloading ad-games (e.g., Candy Crush) in background without your knowledge."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_ClipHist_Name", "Disable Local Clipboard History"), Lang.T("P_ClipHist_Desc", "Disables Win+V feature at system level, so copied passwords do not stay in memory."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "AllowClipboardHistory", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "AllowClipboardHistory", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Dict_Name", "Disable Personal Typing Dictionary"), Lang.T("P_Dict_Desc", "Prevents Windows from learning and saving unique words you type frequently."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\InputPersonalization", "AllowInputPersonalization", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\InputPersonalization", "AllowInputPersonalization", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_BgApp_Name", "Disable Apps Running in Background"), Lang.T("P_BgApp_Desc", "Prevents closed Windows apps from running in the background, eating RAM and collecting data."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", 2),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", disable ? 2 : 0)),

                new PrivacyItem(Lang.T("P_PrivacyAcc_Name", "Disable Access to Personal Data"), Lang.T("P_PrivacyAcc_Desc", "Strictly disables apps' access to Contacts, Calendar, Emails, and Call logs."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsAccessAccountInfo", 2),
                    (disable) => {
                        string p = @"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy";
                        int v = disable ? 2 : 0;
                        SystemUtils.SetRegistry(p, "LetAppsAccessAccountInfo", v);
                        SystemUtils.SetRegistry(p, "LetAppsAccessCalendar", v);
                        SystemUtils.SetRegistry(p, "LetAppsAccessCallHistory", v);
                        SystemUtils.SetRegistry(p, "LetAppsAccessContacts", v);
                        SystemUtils.SetRegistry(p, "LetAppsAccessEmail", v);
                        SystemUtils.SetRegistry(p, "LetAppsAccessMessaging", v);
                        SystemUtils.SetRegistry(p, "LetAppsAccessTasks", v);
                    }),

                new PrivacyItem(Lang.T("P_Xbox_Name", "Xbox and Game Bar Telemetry"), Lang.T("P_Xbox_Desc", "Disables Microsoft's gamer-profiling and background screen recording (Game DVR) features."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\System\GameConfigStore", "GameDVR_Enabled", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_MacRand_Name", "Wi-Fi MAC Address Randomization"), Lang.T("P_MacRand_Desc", "Continuously spoofs your physical MAC address on open networks, preventing tracking."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Wi-Fi", "WLANMACRandomizationEnabled", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Wi-Fi", "WLANMACRandomizationEnabled", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_MFU_Name", "MFU (Most Frequently Used) Tracking"), Lang.T("P_MFU_Desc", "Prevents the system from counting your program opening statistics (beyond Prefetch)."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\EdgeUI", "DisableMFUTracking", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\EdgeUI", "DisableMFUTracking", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_UserAssist_Name", "Disable UserAssist (Launch Logging)"), Lang.T("P_UserAssist_Desc", "Disables counting of program launches and clicks in the Registry at system level."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoInstrumentation", disable ? 1 : 0);
                    }),

                new PrivacyItem(Lang.T("P_RecentDocs_Name", "Disable RecentDocs"), Lang.T("P_RecentDocs_Desc", "Prevents Windows from logging and listing opened documents and images."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoRecentDocsHistory", 1),
                    (disable) => {
                       SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoRecentDocsHistory", disable ? 1 : 0);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoRecentDocsHistory", disable ? 1 : 0);
                    }),

               new PrivacyItem(Lang.T("P_SearchHist_Name", "Disable File Explorer Search History"), Lang.T("P_SearchHist_Desc", "Disables WordWheel function, preventing the search bar from saving secret keywords."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", disable ? 1 : 0);
                        SystemUtils.SetRegistryString(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoComplete", "AutoSuggest", disable ? "no" : "yes");
                    }),

                new PrivacyItem(Lang.T("P_Radar_Name", "Disable RADAR and Diagnostic Logging"), Lang.T("P_Radar_Desc", "Turns off RADAR (HeapLeak) and collection of other hidden software diagnostic data."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\RADAR", "DiagnosticLevel", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\RADAR", "DiagnosticLevel", disable ? 0 : 1);
                        SystemUtils.RunProcess("sc", $"config DiagTrack start= {(disable ? "disabled" : "auto")}");
                    }),

                new PrivacyItem(Lang.T("P_WPBT_Name", "Disable WPBT (Hardware BIOS Spy)"), Lang.T("P_WPBT_Desc", "Prevents the motherboard (BIOS/UEFI) from secretly installing programs into Windows at boot."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager", "DisableWpbtExecution", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager", "DisableWpbtExecution", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_DriverTel_Name", "Hardware-Driver Spies (NVIDIA, AMD, Intel)"), Lang.T("Lang_DriverTel_Desc", "Strictly disables built-in hidden data collection services of video card and CPU drivers."),
                    () => SystemUtils.CheckDriverTelemetry(),
                    (disable) => SystemUtils.DisableDriverTelemetry(disable)),

                new PrivacyItem(Lang.T("P_ETW_Name", "Deep ETW Logging (AutoLoggers)"), Lang.T("P_ETW_Desc", "Disables Windows' deepest event logging engines (DiagTrack-Listener, WdiContextLog) before they start."),
                    () => {
                        int d = SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\WMI\Autologger\AutoLogger-Diagtrack-Listener", "Start", 0);
                        int w = SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\WMI\Autologger\WdiContextLog", "Start", 0);
                        return (d == 1 && w == 1) ? 1 : 0;
                    },
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\WMI\Autologger\AutoLogger-Diagtrack-Listener", "Start", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\WMI\Autologger\WdiContextLog", "Start", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_NetBIOS_Name", "NetBIOS Network Invisibility (Stealth Mode)"), Lang.T("P_NetBIOS_Desc", "Turns off obsolete NetBIOS protocol, so your machine won't reveal its name and shares on public Wi-Fi."),
                    () => SystemUtils.CheckNetBIOS(),
                    (disable) => SystemUtils.DisableNetBIOS(disable)),

                new PrivacyItem(Lang.T("P_DoH_Name", "DNS over HTTPS (DoH) Encryption"), Lang.T("P_DoH_Desc", "Encrypts DNS queries at system level (via HTTPS), hiding visited websites from your ISP."),
                    () => SystemUtils.CheckDoH(),
                    (disable) => SystemUtils.ApplyDoH(disable)),

                new PrivacyItem(Lang.T("P_LastAcc_Name", "MFT Last Access Time"), Lang.T("P_LastAcc_Desc", "Prevents the file system from logging the exact time your files and folders were opened (read)."),
                    () => SystemUtils.CheckLastAccess(),
                    (disable) => SystemUtils.ApplyLastAccess(disable)),

                new PrivacyItem(Lang.T("P_ExeFw_Name", "Telemetry EXE Firewall Shield"), Lang.T("P_ExeFw_Desc", "Physical blocking of outbound internet connection of the most aggressive Windows data collector programs in Windows Firewall."),
                    () => SystemUtils.CheckExeFirewallRules(),
                    (disable) => SystemUtils.ToggleExeFirewallRules(disable)),

                new PrivacyItem(Lang.T("P_IPv6_Name", "Disable IPv6 Protocol (Anti-Leak)"), Lang.T("P_IPv6_Desc", "Completely turns off the vulnerable IPv6 network on the machine, preventing hardware ID leaks."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", 255),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", disable ? 255 : 0)),

                new PrivacyItem(Lang.T("P_SMHNR_Name", "Anti DNS-Leak (SMHNR Disable)"), Lang.T("P_SMHNR_Desc", "Prevents Windows from sending website addresses to the local open cafe router while using a VPN."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows NT\DNSClient", "DisableSmartNameResolution", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows NT\DNSClient", "DisableSmartNameResolution", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_WPAD_Name", "Disable WPAD (Auto-Proxy) Leak"), Lang.T("P_WPAD_Desc", "Security shield: Prevents open Wi-Fi networks (e.g., cafes) from hijacking your traffic to a fake proxy server."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Internet Settings", "AutoDetect", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Internet Settings", "AutoDetect", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_mDNS_Name", "Block mDNS (Multicast DNS)"), Lang.T("P_mDNS_Desc", "Network radio silence: Prevents the machine from constantly shouting its own name to smart devices on port 5353."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows NT\DNSClient", "EnableMulticast", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows NT\DNSClient", "EnableMulticast", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_UPnP_Name", "Disable UPnP / SSDP Network Discovery"), Lang.T("P_UPnP_Desc", "Invisibility: Prevents the machine from appearing and being identifiable on the local network to other users."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SSDPSRV", "Start", 4),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SSDPSRV", "Start", disable ? 4 : 3)),

               new PrivacyItem(Lang.T("P_WebRTC_Name", "Browser WebRTC IP-Leak Prevention"), Lang.T("P_WebRTC_Desc", "Prevents Chrome/Edge video call protocol (WebRTC) from bypassing VPN and revealing your true IP to websites."),
                    () => {
                        string edgePolicy = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "WebRtcIPHandlingPolicy", "") as string;
                        return edgePolicy == "disable_non_proxied_udp" ? 1 : 0;
                    },
                    (disable) => {
                        string val = disable ? "disable_non_proxied_udp" : "default";
                        Microsoft.Win32.Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "WebRtcIPHandlingPolicy", val, Microsoft.Win32.RegistryValueKind.String);
                        Microsoft.Win32.Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Google\Chrome", "WebRtcIPHandlingPolicy", val, Microsoft.Win32.RegistryValueKind.String);
                    }),

                new PrivacyItem(Lang.T("P_Copilot_Name", "Disable Windows Copilot and AI"), Lang.T("P_Copilot_Desc", "Completely disables Windows 11 built-in Artificial Intelligence and cloud-based screen analyses."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_Pagefile_Name", "Clear Pagefile.sys at Shutdown"), Lang.T("P_Pagefile_Desc", "Forensic protection: Automatically and securely overwrites memory content on disk at shutdown, leaving no data traces."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "ClearPageFileAtShutdown", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "ClearPageFileAtShutdown", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_Hiber_Name", "Disable Fast Startup and Hibernation (Hiberfil.sys)"), Lang.T("P_Hiber_Desc", "Prevents the machine from writing full RAM to the drive at shutdown, from which investigators could extract encryption keys."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", disable ? 0 : 1);
                        if (disable) SystemUtils.RunProcess("powercfg", "-h off");
                        else SystemUtils.RunProcess("powercfg", "-h on");
                    }),

                new PrivacyItem(Lang.T("P_Hosts_Name", "Hosts File Level DNS Blacklist"), Lang.T("P_Hosts_Desc", "Physical network blocking: Writes Microsoft data collection servers into Windows Hosts file, preventing connection even at hardware level."),
                    () => {
                        try { return File.ReadAllText(@"C:\Windows\System32\drivers\etc\hosts").Contains("vortex.data.microsoft.com") ? 1 : 0; }
                        catch { return 0; }
                    },
                    (disable) => {
                        string hostsPath = @"C:\Windows\System32\drivers\etc\hosts";
                        string entries = "\n0.0.0.0 vortex.data.microsoft.com\n0.0.0.0 telecommand.telemetry.microsoft.com\n0.0.0.0 oca.telemetry.microsoft.com\n0.0.0.0 sqm.telemetry.microsoft.com\n0.0.0.0 watson.telemetry.microsoft.com";
                        try {
                            string current = File.ReadAllText(hostsPath);
                            if (disable && !current.Contains("vortex.data.microsoft.com")) File.AppendAllText(hostsPath, entries);
                            else if (!disable && current.Contains("vortex.data.microsoft.com")) {
                                current = current.Replace("0.0.0.0 vortex.data.microsoft.com", "").Replace("0.0.0.0 telecommand.telemetry.microsoft.com", "").Replace("0.0.0.0 oca.telemetry.microsoft.com", "").Replace("0.0.0.0 sqm.telemetry.microsoft.com", "").Replace("0.0.0.0 watson.telemetry.microsoft.com", "");
                                File.WriteAllText(hostsPath, current.TrimEnd());
                            }
                        } catch { }
                    }),

                new PrivacyItem(Lang.T("P_AutoSnap_Name", "Auto-Snapshot (Automatic System Restore Point)"), Lang.T("P_AutoSnap_Desc", "Safety net: If enabled, silently creates a backup of the current Windows state before running any Blocks."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\PrivacyShield", "AutoSnapshot", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\PrivacyShield", "AutoSnapshot", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_Quad9_Name", "Force Private DNS (Quad9 No-Log)"), Lang.T("P_Quad9_Desc", "Changes DNS server on all active network cards to a Swiss, encrypted, no-log server (9.9.9.9). Disabling restores to Auto (DHCP)."),
                    () => {
                        try {
                            using (System.Diagnostics.Process p = new System.Diagnostics.Process()) {
                                p.StartInfo.FileName = "powershell.exe";
                                p.StartInfo.Arguments = "-NoProfile -Command \"@((Get-DnsClientServerAddress -AddressFamily IPv4).ServerAddresses) -contains '9.9.9.9'\"";
                                p.StartInfo.UseShellExecute = false;
                                p.StartInfo.RedirectStandardOutput = true;
                                p.StartInfo.CreateNoWindow = true;
                                p.Start();
                                string outStr = p.StandardOutput.ReadToEnd().Trim();
                                p.WaitForExit(3000);
                                return (outStr.Equals("True", StringComparison.OrdinalIgnoreCase)) ? 1 : 0;
                            }
                        } catch { return 0; }
                    },
                   (disable) => {
                        if (disable) {
                            SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command \"Get-NetAdapter | Where-Object Status -eq 'Up' | Set-DnsClientServerAddress -ServerAddresses ('9.9.9.9','149.112.112.112')\"");
                        } else {
                            SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command \"Get-NetAdapter | Set-DnsClientServerAddress -ResetServerAddresses\"");
                        }
                    }),

                new PrivacyItem(Lang.T("P_Flight_Name", "Disable A/B Testing (Flighting)"), Lang.T("P_Flight_Desc", "Microsoft can remotely modify Windows features without your knowledge. This disables the 'Flighting' system."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", "AllowBuildPreview", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", "AllowBuildPreview", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Teredo_Name", "Disable Teredo Tunneling (IPv6 Leak)"), Lang.T("P_Teredo_Desc", "A hidden tunneling protocol capable of bypassing firewalls/VPNs to send IPv6 data over IPv4. Full disable."),
                    () => {
                        try {
                            using (System.Diagnostics.Process p = new System.Diagnostics.Process()) {
                                p.StartInfo.FileName = "netsh";
                                p.StartInfo.Arguments = "interface teredo show state";
                                p.StartInfo.UseShellExecute = false;
                                p.StartInfo.RedirectStandardOutput = true;
                                p.StartInfo.CreateNoWindow = true;
                                p.Start();
                                string outStr = p.StandardOutput.ReadToEnd().ToLower();
                                p.WaitForExit(3000);
                                return outStr.Contains("disabled") || outStr.Contains("letiltva") ? 1 : 0;
                            }
                        } catch { return 0; }
                    },
                    (disable) => {
                        if (disable) {
                            SystemUtils.RunProcess("netsh", "interface teredo set state disabled");
                        } else {
                            SystemUtils.RunProcess("sc", "config iphlpsvc start= auto");
                            SystemUtils.RunProcess("cmd.exe", "/c net start iphlpsvc");
                            SystemUtils.ClearRegistryKey("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\TCPIP\v6Transition");
                            SystemUtils.RunProcess("netsh", "interface teredo set state default");
                            SystemUtils.RunProcess("netsh", "interface teredo set state enterpriseclient");
                        }
                    }),

                new PrivacyItem(Lang.T("P_Sensor_Name", "Disable Hidden Sensors (SensorService)"), Lang.T("P_Sensor_Desc", "Hardware level disable of the service monitoring device tilt, ambient light, and movement (for laptops)."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SensorService", "Start", 4),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SensorService", "Start", disable ? 4 : 3)),

                new PrivacyItem(Lang.T("P_WMP_Name", "Windows Media Player Spying"), Lang.T("P_WMP_Desc", "Prevents the built-in music/video player from sending played file names and lengths to Microsoft."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\MediaPlayer\Preferences", "UsageTracking", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\MediaPlayer\Preferences", "UsageTracking", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_SetTel_Name", "Settings Telemetry"), Lang.T("P_SetTel_Desc", "Prevents Windows from logging and sending how much time you spend in various Settings menus."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "LimitEnhancedDiagnosticDataWindowsAnalytics", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "LimitEnhancedDiagnosticDataWindowsAnalytics", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_SearchTel_Name", "Windows Search Telemetry"), Lang.T("P_SearchTel_Desc", "Strictly forbids local file search (Windows Search) from sending search habit statistics to Microsoft."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowSearchToUseLocation", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowSearchToUseLocation", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "DisableWebSearch", disable ? 1 : 0);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "ConnectedSearchUseWeb", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_VBS_Name", "Disable Windows Script Host (VBS/JS)"), Lang.T("P_VBS_Desc", "Critical protection: Disables VBScript engines. 80% of ransomware/email trojans start via hidden scripts. Normal apps unaffected."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows Script Host\Settings", "Enabled", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows Script Host\Settings", "Enabled", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows Script Host\Settings", "Enabled", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_SMB1_Name", "Permanent SMBv1 Protocol Disable"), Lang.T("P_SMB1_Desc", "Network protection: System-level disable of highly vulnerable, obsolete SMBv1 protocol used by worms like WannaCry to spread."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_AdminShare_Name", "Disable Hidden Administrative Shares"), Lang.T("P_AdminShare_Desc", "Disables auto-created hidden network folders (C$, ADMIN$) used by hackers for Lateral Movement on the network."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "AutoShareWks", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "AutoShareWks", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_RemoteAssist_Name", "Disable Remote Assistance"), Lang.T("P_RemoteAssist_Desc", "Differs from Remote Desktop (RDP). This is the feature used by tech-support scammers to get 'invited' to your machine."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_NTLM_Name", "Force NTLMv2 (Pass-the-Hash Protection)"), Lang.T("P_NTLM_Desc", "Tightens network auth. Prevents machine from exposing Windows password hashes to the network via older, vulnerable protocols (LM/NTLMv1)."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Lsa", "LmCompatibilityLevel", 5),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Lsa", "LmCompatibilityLevel", disable ? 5 : 3)),

                new PrivacyItem(Lang.T("P_RemReg_Name", "Disable Remote Registry"), Lang.T("P_RemReg_Desc", "Hardcore disable of the Windows service that would allow remote reading/modifying of your Registry by other machines (or trojans)."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\RemoteRegistry", "Start", 4),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\RemoteRegistry", "Start", disable ? 4 : 3)),

                new PrivacyItem(Lang.T("P_LSA_Name", "Enable LSA Protection (RunAsPPL)"), Lang.T("P_LSA_Desc", "Prevents malicious programs (e.g., Mimikatz) from reading your Windows password in plain text from memory."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Lsa", "RunAsPPL", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Lsa", "RunAsPPL", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_SRP_Name", "Ransomware Shield (AppData Execution Block)"), Lang.T("P_SRP_Desc", "System-level (SRP) block of .exe running from hidden Temp/AppData folders where 90% of ransomware starts. (Disable temporarily when installing legal apps!)"),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Safer\CodeIdentifiers", "TransparentEnabled", 1),
                    (disable) => {
                        string keyBase = @"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Safer\CodeIdentifiers";
                        string pathsKey = keyBase + @"\0\Paths";

                        if (disable) {
                            SystemUtils.SetRegistry(keyBase, "TransparentEnabled", 1);
                            SystemUtils.SetRegistry(keyBase, "DefaultLevel", 262144);
                            Microsoft.Win32.Registry.SetValue(pathsKey + @"\{Block-AppData}", "ItemData", @"%AppData%\*.exe", Microsoft.Win32.RegistryValueKind.ExpandString);
                            Microsoft.Win32.Registry.SetValue(pathsKey + @"\{Block-LocalAppData}", "ItemData", @"%LocalAppData%\*.exe", Microsoft.Win32.RegistryValueKind.ExpandString);
                            Microsoft.Win32.Registry.SetValue(pathsKey + @"\{Block-Temp}", "ItemData", @"%Temp%\*.exe", Microsoft.Win32.RegistryValueKind.ExpandString);
                            SystemUtils.RunProcess("gpupdate", "/force", 15000);
                        } else {
                            SystemUtils.SetRegistry(keyBase, "TransparentEnabled", 0);
                            SystemUtils.ClearRegistryKey("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Safer\CodeIdentifiers\0\Paths");
                            SystemUtils.RunProcess("gpupdate", "/force", 15000);
                        }
                    }),

                new PrivacyItem(Lang.T("P_OutSMB_Name", "Outbound SMB Leak Preventer (Port 445)"), Lang.T("P_OutSMB_Desc", "Dynamic Firewall (WFP): Prevents machine from attempting to share files via SMB towards the open internet, protecting NTLM hashes. LAN sharing still works."),
                    () => SystemUtils.CheckFirewallRule("PrivacyShield_BlockOutboundSMB"),
                    (disable) => {
                        SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command \"Remove-NetFirewallRule -DisplayName 'PrivacyShield_BlockOutboundSMB' -ErrorAction SilentlyContinue\"");
                        if (disable) {
                            SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command \"New-NetFirewallRule -DisplayName 'PrivacyShield_BlockOutboundSMB' -Direction Outbound -Protocol TCP -RemotePort 445 -RemoteAddress Internet -Action Block -ErrorAction SilentlyContinue\"");
                        }
                    }),

                new PrivacyItem(Lang.T("P_BrowserAdmin_Name", "Revoke Browser Admin Rights"), Lang.T("P_BrowserAdmin_Desc", "Critical protection: Modifies all browser shortcuts so they never launch with Administrator rights. Web viruses cannot take over the PC. (Restores on enable)."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\PrivacyShield", "BrowserRightsRevoked", 1),
                    (disable) => {
                        SystemUtils.ToggleBrowserAdminRights(disable);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\PrivacyShield", "BrowserRightsRevoked", disable ? 1 : 0);
                    }),

                new PrivacyItem(Lang.T("P_OfficeOSM_Name", "MS Office Telemetry Agent (OSM) & CEIP"), Lang.T("P_OfficeOSM_Desc", "Disables the hidden corporate Office Telemetry Agent secretly inventorying opened documents and add-ins, plus disables CEIP."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Osm", "Enablelogging", 0),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Osm", "Enablelogging", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Osm", "EnableUpload", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Common", "ptwoptin", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Common\ClientTelemetry", "DisableTelemetry", disable ? 1 : 0);
                    }),

                new PrivacyItem(Lang.T("P_DotNet_Name", ".NET and Visual Studio Telemetry"), Lang.T("P_DotNet_Desc", "For devs/power users: Disables aggressive, background code and command usage data leakage of MS command line (.NET CLI) and VS Code."),
                    () => {
                        string dotnet = Environment.GetEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", EnvironmentVariableTarget.Machine);
                        return dotnet == "1" ? 1 : 0;
                    },
                    (disable) => {
                        if (disable) {
                            Environment.SetEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", "1", EnvironmentVariableTarget.Machine);
                            Environment.SetEnvironmentVariable("VSCODE_CLI_TELEMETRY_OPTOUT", "1", EnvironmentVariableTarget.Machine);
                        } else {
                            Environment.SetEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", null, EnvironmentVariableTarget.Machine);
                            Environment.SetEnvironmentVariable("VSCODE_CLI_TELEMETRY_OPTOUT", null, EnvironmentVariableTarget.Machine);
                        }
                    }),

                new PrivacyItem(Lang.T("P_MRT_Name", "MRT (Malware Removal Tool) Data Leak"), Lang.T("P_MRT_Desc", "Prevents the built-in MRT running monthly with Windows Update from sending a 'Heartbeat' inventory to MS after every run, even if clean."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\MRT", "DontReportInfectionInformation", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\MRT", "DontReportInfectionInformation", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_SkypeTeams_Name", "Skype and Teams Background Telemetry"), Lang.T("P_SkypeTeams_Desc", "Strict Registry disable preventing built-in comms apps (Skype, Teams) from generating stats on call quality, lengths, IP connections, and contacts."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Skype\Phone", "DisableTelemetry", 1),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Skype\Phone", "DisableTelemetry", disable ? 1 : 0);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Teams", "DisableTelemetry", disable ? 1 : 0);
                    }),

                new PrivacyItem(Lang.T("P_LinkedIn_Name", "Office LinkedIn Integration"), Lang.T("P_LinkedIn_Desc", "Prevents Office 365/2019 apps from background communication with LinkedIn servers and sharing your contacts."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Common\LinkedIn", "EnableLinkedInIntegration", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Common\LinkedIn", "EnableLinkedInIntegration", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Roam_Name", "Disable Office Document 'Roaming'"), Lang.T("P_Roam_Desc", "Prevents Office from syncing 'Resume Reading' locations to MS cloud, avoiding a global log of your reading habits."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Common", "DisableRoaming", 1),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Office\16.0\Common", "DisableRoaming", disable ? 1 : 0)),

                new PrivacyItem(Lang.T("P_NCSI_Name", "Mute Windows Network Monitor (NCSI)"), Lang.T("P_NCSI_Desc", "WARNING: Prevents Windows from 'phoning home' on every network change. Taskbar icon may show 'No Internet' globe while internet works perfectly!"),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\NlaSvc\Parameters\Internet", "EnableActiveProbing", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\NlaSvc\Parameters\Internet", "EnableActiveProbing", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Geoloc_Name", "Geolocation Blinding"), Lang.T("P_Geoloc_Desc", "Permanently disables Windows location service (lfsvc) and sensors, preventing MS and apps from triangulating you via Wi-Fi networks."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", "DisableLocation", 1),
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", "DisableLocation", disable ? 1 : 0);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\lfsvc", "Start", disable ? 4 : 3);
                    }),

                new PrivacyItem(Lang.T("P_Ping_Name", "Tactical Firewall (Invisibility / Ping Drop)"), Lang.T("P_Ping_Desc", "Puts machine in Stealth mode. Windows Firewall silently drops all incoming ICMP (Ping) requests, appearing offline to hacker network scanners."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\OmniGhost", "PingBlocked", 1),
                    (disable) => {
                        if (disable) {
                            SystemUtils.RunProcess("netsh", "advfirewall firewall add rule name=\"OmniGhost_BlockPing\" protocol=icmpv4:8,any dir=in action=block");
                            SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\OmniGhost", "PingBlocked", 1);
                        } else {
                            SystemUtils.RunProcess("netsh", "advfirewall firewall delete rule name=\"OmniGhost_BlockPing\"");
                            SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\OmniGhost", "PingBlocked", 0);
                        }
                    }),

                new PrivacyItem(Lang.T("P_Widgets_Name", "Disable Windows 11 Widgets and News"), Lang.T("P_Widgets_Desc", "Disables the taskbar Widget board (News, Weather, Stocks) constantly consuming internet and RAM."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_BTBeacon_Name", "Disable Bluetooth Beacon Advertising"), Lang.T("P_BTBeacon_Desc", "Prevents your machine from broadcasting Bluetooth identifier signals to nearby smart devices or store sensors."),
                     () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo", "bthAdvertising", 0),
                     (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo", "bthAdvertising", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_EdgeShop_Name", "Edge 'Shopping' and Purchase Profiling"), Lang.T("P_EdgeShop_Desc", "Disables Edge browser's coupon finder feature, which sends every viewed product to Microsoft."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "EdgeShoppingAssistantEnabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "EdgeShoppingAssistantEnabled", disable ? 0 : 1)),

              new PrivacyItem(Lang.T("P_Presence_Name", "Disable Windows 11 Presence Sensing"), Lang.T("P_Presence_Desc", "Prevents machine from using hardware sensors to monitor if you are physically in front of the monitor."),
                    () => SystemUtils.CheckRegistryString(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\checkUserPresence", "Value", "Deny"),
                    (disable) => SystemUtils.SetRegistryString(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\checkUserPresence", "Value", disable ? "Deny" : "Allow")),

                new PrivacyItem(Lang.T("P_Rome_Name", "Disable Shared Experiences (Project Rome)"), Lang.T("P_Rome_Desc", "Prevents cross-device app synchronization and sending activities to the cloud."),
                  () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableRomeDeviceContinueExperience", 0),
                  (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableRomeDeviceContinueExperience", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_NTP_Name", "Disable Time Sync (NTP) Spying"), Lang.T("P_NTP_Desc", "Replaces Microsoft's time server (time.windows.com) with independent time.cloudflare.com so MS doesn't see your boot times."),
                    () => SystemUtils.CheckRegistryString(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\W32Time\Parameters", "NtpServer", "time.cloudflare.com,0x9"),
                    (disable) => {
                        string server = disable ? "time.cloudflare.com,0x9" : "time.windows.com,0x9";
                        SystemUtils.SetRegistryString(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\W32Time\Parameters", "NtpServer", server);
                        SystemUtils.RunProcess("w32tm", $"/config /syncfromflags:manual /manualpeerlist:\"{server}\" /update");
                        SystemUtils.RunProcess("w32tm", "/resync");
                    }),

                new PrivacyItem(Lang.T("P_CloudClip_Name", "Cloud Clipboard Synchronization"), Lang.T("P_CloudClip_Desc", "Prevents Windows from uploading copied passwords and texts to the cloud (Cross-Device Clipboard)."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "AllowCrossDeviceClipboard", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "AllowCrossDeviceClipboard", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_Ink_Name", "Handwriting and Inking Telemetry"), Lang.T("P_Ink_Desc", "Strictly disables the transmission of mouse/pen movements and linguistic data to Microsoft."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\TextInput", "AllowLinguisticDataCollection", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\TextInput", "AllowLinguisticDataCollection", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_FontProv_Name", "Font Download Spying"), Lang.T("P_FontProv_Desc", "Prevents Windows from downloading fonts in the background, revealing the language of visited websites."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableFontProviders", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableFontProviders", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_ExpAds_Name", "Disable File Explorer Ads"), Lang.T("P_ExpAds_Desc", "Disables OneDrive subscription offers and unwanted 'Sync Provider' ads in Windows Explorer."),
                    () => SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSyncProviderNotifications", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSyncProviderNotifications", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_StartProm_Name", "Start Menu Promotions and Recommendations"), Lang.T("P_StartProm_Desc", "Completely eradicates paid app recommendations (Recommended section) appearing in the Start menu and Search."),
                    () => {
                        int a = SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Explorer", "HideRecommendedSection", 1);
                        int b = SystemUtils.CheckRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", 0);
                        return (a == 1 && b == 1) ? 1 : 0;
                    },
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Explorer", "HideRecommendedSection", disable ? 1 : 0);
                        SystemUtils.SetRegistry(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_CDP_Name", "Disable Connected Devices Platform (CDP)"), Lang.T("P_CDP_Desc", "Disables the CDP service which constantly syncs your activities and clipboard to other devices via cloud."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableCdp", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableCdp", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_EdgeFollow_Name", "Edge Web Profiling and 'Follow'"), Lang.T("P_EdgeFollow_Desc", "Disables the latest Edge features (Personalization, Follow) sending full browsing history to MS for profiling."),
                    () => {
                        int p = SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "PersonalizationReportingEnabled", 0);
                        int f = SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "EdgeFollowEnabled", 0);
                        return (p == 1 && f == 1) ? 1 : 0;
                    },
                    (disable) => {
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "PersonalizationReportingEnabled", disable ? 0 : 1);
                        SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "EdgeFollowEnabled", disable ? 0 : 1);
                    }),

                new PrivacyItem(Lang.T("P_EdgeCompose_Name", "Edge AI Writing Assistant (Inline Compose)"), Lang.T("P_EdgeCompose_Desc", "Strictly disables Edge's built-in AI writer which monitors typed text in every input field and sends it to cloud."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "ComposeInlineEnabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "ComposeInlineEnabled", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_EdgeApi_Name", "Website AI API Access"), Lang.T("P_EdgeApi_Desc", "Disables built-in AI APIs in the browser, preventing visited websites from querying local AI models for profiling."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "BuiltInAiApisEnabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "BuiltInAiApisEnabled", disable ? 0 : 1)),

                new PrivacyItem(Lang.T("P_EdgeDef_Name", "Default Browser Campaigns"), Lang.T("P_EdgeDef_Desc", "Disables aggressive, full-screen ads and pop-ups demanding you to make Microsoft Edge the default browser."),
                    () => SystemUtils.CheckRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "DefaultBrowserSettingEnabled", 0),
                    (disable) => SystemUtils.SetRegistry(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge", "DefaultBrowserSettingEnabled", disable ? 0 : 1))
            };
        }

        public static List<CleanupItem> GetCleanupItems()
        {
            return new List<CleanupItem>
            {
                new CleanupItem(Lang.T("C_Browser_Name", "All Browsers (History, Cookie, Cache)"), Lang.T("C_Browser_Desc", "Deletes browser history and cookies."),
                    () => SystemUtils.CleanBrowsers(true, false)),

                new CleanupItem(Lang.T("C_Pw_Name", "Browser Saved Passwords"), Lang.T("C_Pw_Desc", "WARNING: Deletes saved logins."),
                    () => SystemUtils.CleanBrowsers(false, true), false),

                new CleanupItem(Lang.T("C_Thumb_Name", "Thumbnails and Icons (Thumb/Icon Cache)"), Lang.T("C_Thumb_Desc", "Deletes hidden thumbnails of opened images."),
                    () => {
                        string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Explorer");
                        SystemUtils.ClearDirectory(p, "thumbcache*.db");
                        SystemUtils.ClearDirectory(p, "iconcache*.db");
                    }),

                new CleanupItem(Lang.T("C_UserAssist_Name", "Program Launches (UserAssist & RunMRU)"), Lang.T("C_UserAssist_Desc", "Deletes Registry records of how many times you launched programs."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\RunMRU");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\TypedURLs");
                    }),

                new CleanupItem(Lang.T("C_BAM_Name", "Deep Forensic Traces (BAM, ShimCache)"), Lang.T("C_BAM_Desc", "Deletes memory manager's second-exact program launch logs."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\MuiCache");
                        try {
                            using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\AppCompatCache", true)) {
                                if (key != null) key.DeleteValue("AppCompatCache", false);
                            }
                        } catch { }
                        try {
                            using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\bam\State\UserSettings", true)) {
                                if (key != null) {
                                    foreach (var sub in key.GetSubKeyNames()) {
                                        using (var subKey = key.OpenSubKey(sub, true)) {
                                            if (subKey != null) {
                                                foreach (var val in subKey.GetValueNames()) {
                                                    if (val != "SequenceNumber" && val != "Version") subKey.DeleteValue(val, false);
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        } catch { }
                    }),

                new CleanupItem(Lang.T("C_Bags_Name", "Folder History (ShellBags)"), Lang.T("C_Bags_Desc", "Deletes the names and locations of all folders ever opened."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\BagMRU");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags");
                    }),

                new CleanupItem(Lang.T("C_Prefetch_Name", "Delete Prefetch Folder"), Lang.T("C_Prefetch_Desc", "Deletes program launch cache."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch"))),

                new CleanupItem(Lang.T("C_Temp_Name", "Temporary Files (Temp)"), Lang.T("C_Temp_Desc", "Deletes Windows temporary identifiers."),
                    () => { SystemUtils.ClearDirectory(Path.GetTempPath()); SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp")); }),

                new CleanupItem(Lang.T("C_Recent_Name", "Recent Files"), Lang.T("C_Recent_Desc", "Deletes hidden links to 'Recently used' files."),
                    () => {
                        SystemUtils.ClearDirectory(Environment.GetFolderPath(Environment.SpecialFolder.Recent));
                    }),

                new CleanupItem(Lang.T("C_Timeline_Name", "Activity Cache (Timeline DB)"), Lang.T("C_Timeline_Desc", "Deletes local MS Account databases (SQLite)."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c net stop CDPSvc /y");
                        System.Threading.Thread.Sleep(1000);
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ConnectedDevicesPlatform"));
                        SystemUtils.RunProcess("cmd.exe", "/c net start CDPSvc");
                    }),

                new CleanupItem(Lang.T("C_DNS_Name", "Clear DNS Cache & Recycle Bin"), Lang.T("C_DNS_Desc", "Flushes network name resolution and the Recycle Bin."),
                    () => {
                        SystemUtils.RunProcess("ipconfig", "/flushdns");
                        SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command Clear-RecycleBin -Force");
                    }),

                new CleanupItem(Lang.T("C_USN_Name", "USN Journal (File System Log)"), Lang.T("C_USN_Desc", "Deletes the deep log of the NTFS file system."),
                    () => SystemUtils.RunProcess("fsutil", "usn deletejournal /d c:")),


               new CleanupItem(Lang.T("C_SRUM_Name", "SRUM and Amcache (App logs)"), Lang.T("C_SRUM_Desc", "Deletes deep network traffic databases."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c net stop DPS /y");
                        Thread.Sleep(1000);
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\SRU"));
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"AppCompat\Programs"));
                        SystemUtils.RunProcess("cmd.exe", "/c net start DPS");
                    }),

                new CleanupItem(Lang.T("C_Search_Name", "Windows Search Index (Search.edb)"), Lang.T("C_Search_Desc", "Deletes the index of textual content of files."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c net stop WSearch /y");
                        Thread.Sleep(1000);
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Search\Data\Applications\Windows"));
                        SystemUtils.RunProcess("cmd.exe", "/c net start WSearch");
                    }),

                new CleanupItem(Lang.T("C_Recall_Name", "Recall AI Database (Snapshots)"), Lang.T("C_Recall_Desc", "Destroys hidden screenshots."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"CoreAIPlatform\Recorder"))),

                new CleanupItem(Lang.T("C_Copilot_Name", "Copilot Chat History"), Lang.T("C_Copilot_Desc", "Deletes the AI assistant's local cache."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\User Data\Default\ExtractedStorage"))),

                new CleanupItem(Lang.T("C_WER_Name", "Windows Error Reporting (WER Logs)"), Lang.T("C_WER_Desc", "Deletes memory dumps of past crashes."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Windows\WER\ReportArchive");
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Windows\WER\ReportQueue");
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\WER\ReportArchive"));
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\WER\ReportQueue"));
                    }),

                new CleanupItem(Lang.T("C_Loc_Name", "Location Cache"), Lang.T("C_Loc_Desc", "Deletes GPS and Wi-Fi based movement data."),
                    () => SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Windows\Location")),

                new CleanupItem(Lang.T("C_Chat_Name", "Desktop Chat Apps (Discord, Viber, etc.)"), Lang.T("C_Chat_Desc", "Deletes cached images."),
                    () => {
                        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        SystemUtils.ClearDirectory(Path.Combine(roaming, @"discord\Cache"));
                        SystemUtils.ClearDirectory(Path.Combine(roaming, @"discord\Code Cache"));
                        SystemUtils.ClearDirectory(Path.Combine(local, @"ViberPC\data\Cache"));
                        SystemUtils.ClearDirectory(Path.Combine(roaming, @"Telegram Desktop\tdata\user_data\cache"));
                    }),

               new CleanupItem(Lang.T("C_Clip_Name", "Clipboard History"), Lang.T("C_Clip_Desc", "Deletes Win+V history of previously copied texts and images."),
                    () => {
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Clipboard"));
                        SystemUtils.RunProcess("cmd.exe", "/c echo off | clip");
                        SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command \"Set-Clipboard -Value $null\"");
                    }),

                new CleanupItem(Lang.T("C_Print_Name", "Print Spooler"), Lang.T("C_Print_Desc", "Deletes copies of documents sent to print."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c net stop spooler /y");
                        Thread.Sleep(500);
                        SystemUtils.ClearDirectory(@"C:\Windows\System32\spool\PRINTERS");
                        SystemUtils.RunProcess("cmd.exe", "/c net start spooler");
                    }),

                new CleanupItem(Lang.T("C_Speech_Name", "Speech Recognition and Voice Cache"), Lang.T("C_Speech_Desc", "Deletes voice samples recorded by the machine."),
                    () => {
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Speech_OneCore"));
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Packages\Microsoft.Windows.Cortana_cw5n1h2txyewy\LocalState\Speech"));
                    }),

                new CleanupItem(Lang.T("C_Sync_Name", "Settings Synchronization Log"), Lang.T("C_Sync_Desc", "Deletes the cache of data synced to MS account."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\SettingSync"))),

                new CleanupItem(Lang.T("C_Evtx_Name", "Windows Event Logs"), Lang.T("C_Evtx_Desc", "EMPTIES all blackboxes of the system."),
                    () => SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command \"Get-WinEvent -ListLog * | ForEach-Object { Wevtutil.exe cl $_.LogName }\"")),

                new CleanupItem(Lang.T("C_USB_Name", "USB Connection Traces"), Lang.T("C_USB_Desc", "Deletes serial numbers of inserted pendrives."),
                    () => SystemUtils.ClearRegistryKey("HKLM", @"SYSTEM\CurrentControlSet\Enum\USBSTOR")),

                new CleanupItem(Lang.T("C_Wifi_Name", "Saved Wi-Fi Profiles"), Lang.T("C_Wifi_Desc", "Deletes names and passwords of all Wi-Fi networks."),
                    () => SystemUtils.RunProcess("netsh.exe", "wlan delete profile name=* i=*")),

                new CleanupItem(Lang.T("C_Crypt_Name", "Encrypted URL and File Cache (Cryptnet)"), Lang.T("C_Crypt_Desc", "Deletes logs of digital signatures."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"AppData\LocalLow\Microsoft\CryptnetUrlCache"))),

                new CleanupItem(Lang.T("C_DefHist_Name", "Windows Defender Blackbox (Scans)"), Lang.T("C_DefHist_Desc", "Deletes antivirus logs of destroyed files."),
                    () => SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Windows Defender\Scans\History")),

                new CleanupItem(Lang.T("C_OpenSave_Name", "File Open/Save Dialog History"), Lang.T("C_OpenSave_Desc", "Deletes hidden history of 'Open/Save' dialogs."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\ComDlg32\OpenSavePidlMRU");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\ComDlg32\LastVisitedPidlMRU");
                    }),

                new CleanupItem(Lang.T("C_Crash_Name", "System Crash Memory Dumps (CrashDumps)"), Lang.T("C_Crash_Desc", "Deletes RAM footprints from the disk."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\Windows\Minidump");
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"CrashDumps"));
                    }),

                new CleanupItem(Lang.T("C_SetupAPI_Name", "SetupAPI Logs (Hardware Evidence)"), Lang.T("C_SetupAPI_Desc", "Deletes deep textual log of all ever connected hardware (USB, Phone)."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\Windows\inf", "setupapi.dev*.log");
                        SystemUtils.ClearDirectory(@"C:\Windows\inf", "setupapi.offline*.log");
                    }),

                new CleanupItem(Lang.T("C_BTPair_Name", "Bluetooth Pairing History"), Lang.T("C_BTPair_Desc", "Deletes MAC addresses of all ever paired phones and headsets from Registry."),
                    () => SystemUtils.ClearRegistryKey("HKLM", @"SYSTEM\CurrentControlSet\Services\BTHPORT\Parameters\Devices")),

                new CleanupItem(Lang.T("C_NetProf_Name", "Deep Registry Trace of Network Profiles"), Lang.T("C_NetProf_Desc", "Deletes historical log of connected Wi-Fi and Wired (Ethernet) networks from Registry."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\Profiles");
                        SystemUtils.ClearRegistryKey("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\Signatures\Unmanaged");
                    }),

                new CleanupItem(Lang.T("C_PSHist_Name", "PowerShell Command History (!)"), Lang.T("C_PSHist_Desc", "CRITICAL: Deletes the hidden text file storing all commands ever typed in plain text."),
                    () => {
                        string psHistory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\PowerShell\PSReadLine");
                        SystemUtils.ClearDirectory(psHistory, "ConsoleHost_history.txt");
                    }),

                new CleanupItem(Lang.T("C_Mount_Name", "Mount Points Trace (MountPoints2)"), Lang.T("C_Mount_Desc", "Deletes drive letters of connected pendrives and user access traces."),
                    () => SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\MountPoints2")),

                new CleanupItem(Lang.T("C_WUCache_Name", "Windows Update Download Cache"), Lang.T("C_WUCache_Desc", "Deletes obsolete update cache taking up disk space (can be gigabytes)."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c net stop wuauserv /y");
                        System.Threading.Thread.Sleep(1000);
                        SystemUtils.ClearDirectory(@"C:\Windows\SoftwareDistribution\Download");
                        SystemUtils.RunProcess("cmd.exe", "/c net start wuauserv");
                    }),

                new CleanupItem(Lang.T("C_ETL_Name", "Telemetry Waiting Cache (ETL files)"), Lang.T("C_ETL_Desc", "Deletes hidden data packets already collected by DiagTrack waiting to be sent."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\DiagnosticLogCSP\Collectors", "*.etl");
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Diagnosis\ETLLogs", "*.etl");
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Diagnosis\DownloadedSettings");
                    }),

                new CleanupItem(Lang.T("C_DO_Name", "Delivery Optimization (P2P) Cache"), Lang.T("C_DO_Desc", "Deletes hidden Windows Update fragment files downloaded in background (can be gigabytes)."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c net stop dosvc /y");
                        System.Threading.Thread.Sleep(1000);
                        SystemUtils.ClearDirectory(@"C:\Windows\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache");
                        SystemUtils.ClearDirectory(@"C:\Windows\SoftwareDistribution\DeliveryOptimization");
                        SystemUtils.RunProcess("cmd.exe", "/c net start dosvc");
                    }),

                new CleanupItem(Lang.T("C_OfficeRec_Name", "MS Office Recent Documents"), Lang.T("C_OfficeRec_Desc", "Deletes hidden file open (LNK) histories of Word, Excel, and PowerPoint."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Office\Recent"))),

                new CleanupItem(Lang.T("C_Media_Name", "Media Player (WMP, VLC) Logs"), Lang.T("C_Media_Desc", "Deletes last video/audio file openings stored in Registry by WMP and VLC."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\MediaPlayer\Player\RecentFileList");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\VideoLAN\VLC\list");
                    }),

                new CleanupItem(Lang.T("C_DX_Name", "DirectX Shader Cache"), Lang.T("C_DX_Desc", "Deletes video card texture logs (Can reveal 3D programs or games used)."),
                    () => {
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"D3DSCache"));
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"NVIDIA\DXCache"));
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"AMD\DxCache"));
                    }),

                new CleanupItem(Lang.T("C_ETW_Name", "ETW Traces (WMI Logs)"), Lang.T("C_ETW_Desc", "PrivaZer's secret weapon: Deletes deep-level, binary performance logs of Event Tracing for Windows."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\Windows\System32\LogFiles\WMI", "*.etl");
                        SystemUtils.ClearDirectory(@"C:\Windows\System32\LogFiles\WMI\RtBackup", "*.etl");
                    }),

                new CleanupItem(Lang.T("C_Quar_Name", "Windows Defender Quarantine"), Lang.T("C_Quar_Desc", "Deletes files and copies locked in quarantine deemed suspicious by antivirus."),
                    () => SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Windows Defender\Quarantine")),

                new CleanupItem(Lang.T("C_MapDrive_Name", "Mapped Drives History (MRU)"), Lang.T("C_MapDrive_Desc", "Deletes Registry log of connected NAS and shared server folders (Map Network Drive)."),
                    () => SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Map Network Drive MRU")),

                new CleanupItem(Lang.T("C_Font_Name", "FontCache"), Lang.T("C_Font_Desc", "Deletes log of used fonts (can reveal editing of special documents)."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c net stop FontCache /y");
                        System.Threading.Thread.Sleep(500);
                        SystemUtils.ClearDirectory(@"C:\Windows\ServiceProfiles\LocalService\AppData\Local\FontCache");
                        SystemUtils.ClearDirectory(@"C:\Windows\ServiceProfiles\LocalService\AppData\Local\FontCache\Fonts");
                        SystemUtils.RunProcess("cmd.exe", "/c net start FontCache");
                    }),

               new CleanupItem(Lang.T("C_Tray_Name", "Taskbar Notification Icons (TrayNotify)"), Lang.T("C_Tray_Desc", "Deletes Registry icons of programs that ever appeared in the taskbar notification area."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\TrayNotify");
                    }),

                new CleanupItem(Lang.T("C_Burn_Name", "CD/DVD Burn Cache"), Lang.T("C_Burn_Desc", "Classic DFIR trace: deletes secret copies of files dragged to optical disk but stuck."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Burn"))),

                new CleanupItem(Lang.T("C_Sleep_Name", "Sleep Study and Power Logs"), Lang.T("C_Sleep_Desc", "Windows records when you closed the laptop, time away, and on which network."),
                    () => SystemUtils.ClearDirectory(@"C:\Windows\System32\SleepStudy")),

                new CleanupItem(Lang.T("C_BITS_Name", "BITS Download Manager Log"), Lang.T("C_BITS_Desc", "Deletes download (qmgr) databases of the Background Intelligent Transfer Service."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c net stop bits /y");
                        System.Threading.Thread.Sleep(500);
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Network\Downloader", "*.dat");
                        SystemUtils.RunProcess("cmd.exe", "/c net start bits");
                    }),

                new CleanupItem(Lang.T("C_PCA_Name", "PCA AppLaunch Logs (Win 11)"), Lang.T("C_PCA_Desc", "Brand new Win11 trace: Text log of the Program Compatibility Assistant for every launched program."),
                    () => SystemUtils.ClearDirectory(@"C:\Windows\Pca", "*.txt")),

                new CleanupItem(Lang.T("C_Radar_Name", "RADAR Memory Diagnostics"), Lang.T("C_Radar_Desc", "Newly discovered execution trace: Launch profiles and folders created by memory leak monitor."),
                    () => SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\RADAR\HeapLeakDetection")),

                new CleanupItem(Lang.T("C_RegRecent_Name", "RecentDocs (Registry Trace)"), Lang.T("C_RegRecent_Desc", "File open and sequence list grouped by extension (.jpg, .pdf) hiding in Registry."),
                    () => SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\RecentDocs")),

                new CleanupItem(Lang.T("C_Cred_Name", "Credentials and Windows Vault"), Lang.T("C_Cred_Desc", "Deletes saved network (NAS, RDP) passwords and Windows authentications from Credential Manager."),
                    () => {
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Credentials"));
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Credentials"));
                        SystemUtils.RunProcess("cmd.exe", "/c cmdkey /list | ForEach-Object { if($_ -match 'Target: (.*)') { cmdkey /delete:$($Matches[1]) } }");
                    }),

                new CleanupItem(Lang.T("C_WebCache_Name", "WebCacheV01.dat (Locked ESE Database)"), Lang.T("C_WebCache_Desc", "Forcefully clears Windows' deepest locked network and browsing database."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c taskkill /f /im taskhostw.exe");
                        System.Threading.Thread.Sleep(500);
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\WebCache"));
                    }),

                new CleanupItem(Lang.T("C_ODL_Name", "OneDrive ODL File Telemetry"), Lang.T("C_ODL_Desc", "Deletes OneDrive's highly detailed, encrypted diagnostic logs of your file movements."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\OneDrive\logs"), "*.odl*")),

                new CleanupItem(Lang.T("C_VSS_Name", "Destroy VSS (Shadow Copies)"), Lang.T("C_VSS_Desc", "CRITICAL: Deletes hidden Windows backups from drive, preventing recovery of past deleted data."),
                    () => {
                        var result = MessageBox.Show(Lang.T("Msg_VSSPrompt",
                            "WARNING! Permanent deletion of System Restore points and shadow copies.\n\n" +
                            "This action has the following risks:\n" +
                            "1. You will NOT be able to restore Windows to a previous state upon error.\n" +
                            "2. All previous backups (System Restore) will be destroyed.\n" +
                            "3. Removes remnants of previously deleted files from the hidden VSS area.\n\n" +
                            "Are you sure you want to proceed with deletion?"),
                            Lang.T("Title_Critical", "Critical Confirmation"),
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning);

                        if (result == DialogResult.Yes)
                        {
                            SystemUtils.RunProcess("cmd.exe", "/c vssadmin delete shadows /all /quiet");
                        }
                    }),

                new CleanupItem(Lang.T("C_ADS_Name", "Delete Alternate Data Streams (NTFS ADS)"), Lang.T("C_ADS_Desc", "Cybersecurity scan: Finds and deletes invisible parasite data hidden 'behind' files (e.g., Zone.Identifier)."),
                    () => {
                     SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command \"@($env:USERPROFILE + '\\Downloads', $env:USERPROFILE + '\\Desktop') | ForEach-Object { Get-ChildItem -Path $_ -Recurse -File -ErrorAction SilentlyContinue } | Get-Item -Stream * -ErrorAction SilentlyContinue | Where-Object Stream -ne ':$DATA' | Remove-Item -ErrorAction SilentlyContinue\"");
                    }, true),

                new CleanupItem(Lang.T("C_RDP_Name", "Remote Desktop (RDP) Registry Traces"), Lang.T("C_RDP_Desc", "Deletes IP addresses, names, and login IDs of all ever remotely accessed computers from Registry."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Terminal Server Client\Default");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Terminal Server Client\Servers");
                    }),

                new CleanupItem(Lang.T("C_ExplorerUrl_Name", "File Explorer Address Bar History"), Lang.T("C_ExplorerUrl_Desc", "Deletes custom folder paths typed into the Windows Explorer address bar from Registry."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\TypedPaths");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\WordWheelQuery");
                    }),

                new CleanupItem(Lang.T("C_Store_Name", "Microsoft Store Cache"), Lang.T("C_Store_Desc", "Deletes local hidden cache of downloaded and viewed apps."),
                    () => {
                        SystemUtils.RunProcess("wsreset.exe", "");
                        System.Threading.Thread.Sleep(1500);
                        SystemUtils.RunProcess("cmd.exe", "/c taskkill /F /IM WinStore.App.exe /T");
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalCache"));
                    }),

                new CleanupItem(Lang.T("C_DefAll_Name", "Windows Defender Full History Wipe"), Lang.T("C_DefAll_Desc", "Uses the official command line tool to delete the entire scan and threat history."),
                    () => {
                        string mpCmdRun = @"C:\ProgramData\Microsoft\Windows Defender\Platform\";
                        try {
                            var dirs = Directory.GetDirectories(mpCmdRun).OrderByDescending(d => d);
                            foreach(var dir in dirs) {
                                string exe = Path.Combine(dir, "MpCmdRun.exe");
                                if (File.Exists(exe)) {
                                    SystemUtils.RunProcess(exe, "-RemoveDefinitions -All");
                                    break;
                                }
                            }
                        } catch { }
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Windows Defender\Support");
                    }),

                new CleanupItem(Lang.T("C_SetSearch_Name", "Settings Search History"), Lang.T("C_SetSearch_Desc", "Deletes search terms typed into Windows Settings."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Windows\CurrentVersion\ApplicationFrame\Settings");
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Packages\windows.immersivecontrolpanel_cw5n1h2txyewy\LocalState\Indexed"));
                    }),

                new CleanupItem(Lang.T("C_FwLog_Name", "Open Ports / Firewall Log (Pfirewall.log)"), Lang.T("C_FwLog_Desc", "Deletes Windows Firewall hidden log revealing which IPs your machine communicated with."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c net stop mpssvc /y");
                        System.Threading.Thread.Sleep(500);
                        SystemUtils.ClearDirectory(@"C:\Windows\System32\LogFiles\Firewall", "pfirewall*.log");
                        SystemUtils.RunProcess("cmd.exe", "/c net start mpssvc");
                    }),

                new CleanupItem(Lang.T("C_AccPic_Name", "Windows Account Picture History"), Lang.T("C_AccPic_Desc", "Deletes remnants of previously used profile pictures from C:\\ProgramData\\Microsoft\\User Account Pictures."),
                    () => SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\User Account Pictures")),

               new CleanupItem(Lang.T("C_ActionC_Name", "Action Center Full Clear"), Lang.T("C_ActionC_Desc", "Kills WpnUserService and deletes the text database of all popped up notifications (emails, Teams, Viber)."),
                    () => {
                        SystemUtils.RunProcess("powershell.exe", "-NoProfile -Command \"Stop-Service -Name WpnUserService_* -Force -ErrorAction SilentlyContinue\"");
                        System.Threading.Thread.Sleep(1000);
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Notifications"), "*.db");
                    }),

                new CleanupItem(Lang.T("C_ARP_Name", "Flush ARP Table (Network Map)"), Lang.T("C_ARP_Desc", "Deletes physical MAC addresses of other devices (routers, machines) on the local network from memory."),
                    () => SystemUtils.RunProcess("netsh", "interface ip delete arpcache")),

               new CleanupItem(Lang.T("C_WinBT_Name", "Windows Update Hidden Junk ($Windows.~BT)"), Lang.T("C_WinBT_Desc", "Deletes hidden installation folders left after major Windows updates."),
                    () => {
                        string sysRoot = Path.GetPathRoot(Environment.SystemDirectory);
                        SystemUtils.ClearDirectory(Path.Combine(sysRoot, "$Windows.~BT"));
                        SystemUtils.ClearDirectory(Path.Combine(sysRoot, "$Windows.~WS"));
                    }),

                new CleanupItem(Lang.T("C_CryptNet_Name", "Cryptnet SSL Cache"), Lang.T("C_CryptNet_Desc", "Deep log: Deletes security certificates of downloaded files and visited HTTPS sites."),
                    () => {
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\CryptnetUrlCache"));
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\CryptnetUrlCache"));
                    }),

                new CleanupItem(Lang.T("C_OfficeHist_Name", "MS Office and Adobe PDF Deep History"), Lang.T("C_OfficeHist_Desc", "Deletes exact paths of ever opened Word, Excel, PowerPoint, and PDF files from Registry."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Office\16.0\Word\User MRU");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Office\16.0\Excel\User MRU");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Office\16.0\PowerPoint\User MRU");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Adobe\Acrobat Reader\DC\AVU\RecentFiles");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Adobe\Acrobat Reader\DC\AVU\RecentFolders");
                    }),

                new CleanupItem(Lang.T("C_RdpBitmap_Name", "RDP Bitmap Cache (Screen Fragments)"), Lang.T("C_RdpBitmap_Desc", "Deletes cached screen fragments by RDP, which could reveal what was on your monitor."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Terminal Server Client\Cache"), "*.bin")),

                new CleanupItem(Lang.T("C_MFT_Name", "Overwrite MFT Ghost Names (Master File Table)"), Lang.T("C_MFT_Desc", "Anti-Forensic trick: Overwrites names of deleted files using tens of thousands of random empty files."),
                    () => SystemUtils.WipeMFTRecords(), false),

                new CleanupItem(Lang.T("C_OfficeAuto_Name", "MS Office AutoRecovery (Backups)"), Lang.T("C_OfficeAuto_Desc", "CRITICAL: Deletes background saved fragments of Word/Excel, revealing plain text of password-protected files!"),
                    () => {
                        string roamApp = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        SystemUtils.ClearDirectory(Path.Combine(roamApp, @"Microsoft\Word"), "*.asd");
                        SystemUtils.ClearDirectory(Path.Combine(roamApp, @"Microsoft\Excel"), "*.xar");
                        SystemUtils.ClearDirectory(Path.Combine(roamApp, @"Microsoft\Excel"), "*.asd");
                        SystemUtils.ClearDirectory(Path.Combine(localApp, @"Microsoft\Office\UnsavedFiles"));
                    }),

                new CleanupItem(Lang.T("C_OfficeCache_Name", "MS Office Document Cache (File Cache)"), Lang.T("C_OfficeCache_Desc", "Deletes Office deep cache (physical copies of files opened/edited from cloud)."),
                    () => {
                        SystemUtils.RunProcess("cmd.exe", "/c taskkill /F /IM msosync.exe /T");
                        System.Threading.Thread.Sleep(500);
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Office\16.0\OfficeFileCache"));
                        SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Office\15.0\OfficeFileCache"));
                    }),

                new CleanupItem(Lang.T("C_OfficeTrust_Name", "MS Office Trust Records (Macro Permissions)"), Lang.T("C_OfficeTrust_Desc", "Forensic trace: Deletes filenames from Registry where you allowed macros to run."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Office\16.0\Word\Security\Trusted Documents\TrustRecords");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Office\16.0\Excel\Security\Trusted Documents\TrustRecords");
                        SystemUtils.ClearRegistryKey("HKCU", @"Software\Microsoft\Office\16.0\PowerPoint\Security\Trusted Documents\TrustRecords");
                    }),

                new CleanupItem(Lang.T("C_OfficeDiag_Name", "MS Office Telemetry and Diagnostic Logs"), Lang.T("C_OfficeDiag_Desc", "Deletes local Office XML/Log files regarding editing habits and error codes."),
                    () => {
                        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        SystemUtils.ClearDirectory(Path.Combine(localApp, @"Microsoft\Office\16.0\Telemetry"));
                        SystemUtils.ClearDirectory(Path.Combine(localApp, @"Microsoft\Office\16.0\WebServiceCache"));
                    }),

                new CleanupItem(Lang.T("C_OutMell_Name", "Outlook Hidden Attachments (SecureTemp)"), Lang.T("C_OutMell_Desc", "CRITICAL DFIR TRACE: Weeds out opened email attachments 'forgotten' in secret folder."),
                    () => {
                        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        SystemUtils.ClearDirectory(Path.Combine(localApp, @"Microsoft\Windows\INetCache\Content.Outlook"));
                        SystemUtils.ClearDirectory(Path.Combine(localApp, @"Microsoft\Windows\Temporary Internet Files\Content.Outlook"));
                    }),

                new CleanupItem(Lang.T("C_Uproof_Name", "Office Personal Dictionary (UProof)"), Lang.T("C_Uproof_Desc", "Deletes custom words and names learned by Word/Excel."),
                    () => {
                        string roamApp = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                        SystemUtils.ClearDirectory(Path.Combine(roamApp, @"Microsoft\UProof"), "*.dic");
                    }),

                new CleanupItem(Lang.T("C_WUDB_Name", "Windows Update History (DataStore.edb)"), Lang.T("C_WUDB_Desc", "Deletes deep database recording all updates and driver installs."),
                     () => {
                         SystemUtils.RunProcess("cmd.exe", "/c net stop wuauserv /y");
                         System.Threading.Thread.Sleep(500);
                         SystemUtils.ClearDirectory(@"C:\Windows\SoftwareDistribution\DataStore");
                         SystemUtils.RunProcess("cmd.exe", "/c net start wuauserv");
                     }),


                new CleanupItem(Lang.T("C_SysProf_Name", "SystemProfile Hidden Logs"), Lang.T("C_SysProf_Desc", "Deletes network and Temp folders of the highest privileged Windows internal account."),
                     () => {
                         SystemUtils.ClearDirectory(@"C:\Windows\System32\config\systemprofile\AppData\Local\Temp");
                         SystemUtils.ClearDirectory(@"C:\Windows\System32\config\systemprofile\AppData\Local\Microsoft\Windows\INetCache");
                     }),

                new CleanupItem(Lang.T("C_GpuTel_Name", "GPU Telemetry Remnants (NVIDIA/AMD)"), Lang.T("C_GpuTel_Desc", "Deletes hardware analytics log files left behind by video card drivers."),
                     () => {
                         SystemUtils.ClearDirectory(@"C:\ProgramData\NVIDIA Corporation\NvTelemetry");
                         SystemUtils.ClearDirectory(@"C:\ProgramData\NVIDIA\NvProfileUpdaterPlugin");
                         SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"AMD\CN"));
                     }),

                new CleanupItem(Lang.T("C_QuickAcc_Name", "Quick Access Database"), Lang.T("C_QuickAcc_Desc", "Deletes history of 'Frequent folders' and pinned items in Explorer left sidebar."),
                     () => {
                         SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Recent\AutomaticDestinations"));
                         SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Recent\CustomDestinations"));
                     }),

                new CleanupItem(Lang.T("C_RegTrans_Name", "Registry Transaction Logs (.regtrans-ms)"), Lang.T("C_RegTrans_Desc", "Deletes Registry background logs preserving traces of deleted settings."),
                     () => {
                         string userPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                         SystemUtils.ClearDirectory(userPath, "NTUSER.DAT{*}");
                         SystemUtils.ClearDirectory(Path.Combine(userPath, @"AppData\Local\Microsoft\Windows"), "UsrClass.dat{*}");
                     }),

                new CleanupItem(Lang.T("C_WMIEvt_Name", "WMI Event Logs and Archive"), Lang.T("C_WMIEvt_Desc", "Deletes background logs of the Windows management database."),
                     () => {
                         SystemUtils.RunProcess("cmd.exe", "/c net stop winmgmt /y");
                         System.Threading.Thread.Sleep(1000);
                         SystemUtils.ClearDirectory(@"C:\Windows\System32\wbem\Repository");
                         SystemUtils.RunProcess("cmd.exe", "/c net start winmgmt");
                     }),

                new CleanupItem(Lang.T("C_Term_Name", "Windows Terminal JSON History"), Lang.T("C_Term_Desc", "Deletes Terminal's hidden state files preserving past command line tabs."),
                    () => SystemUtils.ClearDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState"), "state.json")),

                new CleanupItem(Lang.T("C_Crashpad_Name", "Browser 'Crashpad' and 'Metrics' Logs"), Lang.T("C_Crashpad_Desc", "Deletes deep crash and telemetry blackboxes of Chrome and Edge."),
                    () => {
                        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        SystemUtils.ClearDirectory(Path.Combine(localApp, @"Google\Chrome\User Data\Crashpad"));
                        SystemUtils.ClearDirectory(Path.Combine(localApp, @"Microsoft\Edge\User Data\Crashpad"));
                        SystemUtils.ClearDirectory(Path.Combine(localApp, @"Google\Chrome\User Data\BrowserMetrics"));
                        SystemUtils.ClearDirectory(Path.Combine(localApp, @"Microsoft\Edge\User Data\BrowserMetrics"));
                    }),

                new CleanupItem(Lang.T("C_HwLog_Name", "Hardware-Driver Telemetry and Log (Intel / Logitech)"), Lang.T("C_HwLog_Desc", "Deletes hidden device usage logs of Intel and Logitech (LGHUB) programs."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Intel\Telemetry");
                        SystemUtils.ClearDirectory(@"C:\ProgramData\LGHUB\depots");
                    }),

                new CleanupItem(Lang.T("C_UpdLog_Name", "Google and Edge Update Background Logs"), Lang.T("C_UpdLog_Desc", "Deletes text log files generated by browser update services."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Google\Update\Log");
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\EdgeUpdate\Log");
                    }),

                new CleanupItem(Lang.T("C_EDID_Name", "Monitor and Display (EDID) Registry Traces"), Lang.T("C_EDID_Desc", "Deletes IDs and physical data of all ever connected monitors from Registry."),
                    () => {
                        SystemUtils.ClearRegistryKey("HKLM", @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers\Configuration");
                        SystemUtils.ClearRegistryKey("HKLM", @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers\Connectivity");
                    }),

                new CleanupItem(Lang.T("C_Idb_Name", "Browser Deep Storage (IndexedDB & Local Storage)"), Lang.T("C_Idb_Desc", "Modern websites save massive databases and document copies here instead of cookies."),
                    () => {
                        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        string[] paths = {
                            Path.Combine(localAppData, @"Google\Chrome\User Data\Default\IndexedDB"),
                            Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Local Storage"),
                            Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Session Storage"),
                            Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\IndexedDB"),
                            Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Local Storage"),
                            Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Session Storage")
                        };
                        foreach(var p in paths) { SystemUtils.ClearDirectory(p); }
                    }),

                new CleanupItem(Lang.T("C_Phone_Name", "Phone Link Databases"), Lang.T("C_Phone_Desc", "CRITICAL: Deletes synced SMS and call logs between Windows and your phone from disk."),
                    () => {
                        string phonePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Packages\Microsoft.YourPhone_8wekyb3d8bbwe\LocalCache");
                        string phoneState = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Packages\Microsoft.YourPhone_8wekyb3d8bbwe\LocalState");
                        SystemUtils.ClearDirectory(phonePath);
                        SystemUtils.ClearDirectory(phoneState);
                    }),

                new CleanupItem(Lang.T("C_Bio_Name", "Windows Hello (Biometrics) Usage Logs"), Lang.T("C_Bio_Desc", "Deletes diagnostic logs of face and fingerprint scanners (fingerprint itself is NOT deleted!)."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\Windows\System32\WinBioDatabase", "*.log");
                        SystemUtils.ClearDirectory(@"C:\Windows\System32\LogFiles\WinBio");
                    }),

                new CleanupItem(Lang.T("C_WSL_Name", "WSL (Linux Subsystem) Command History"), Lang.T("C_WSL_Desc", "If you use the built-in Linux subsystem, this deletes hidden bash terminal history."),
                    () => {
                        SystemUtils.RunProcess("wsl", "rm -f ~/.bash_history");
                        SystemUtils.RunProcess("wsl", "history -c");
                    }),

                new CleanupItem(Lang.T("C_CBS_Name", "System File (CBS and DISM) Logs"), Lang.T("C_CBS_Desc", "Deletes Windows deep component-based service logs."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\Windows\Logs\CBS");
                        SystemUtils.ClearDirectory(@"C:\Windows\Logs\DISM");
                    }),

                new CleanupItem(Lang.T("C_Wlan_Name", "Wi-Fi and Network Diagnostic Reports"), Lang.T("C_Wlan_Desc", "Deletes WlanReport html reports logging exact connection times."),
                    () => {
                        SystemUtils.ClearDirectory(@"C:\ProgramData\Microsoft\Windows\WlanReport");
                        SystemUtils.ClearDirectory(@"C:\Windows\System32\WDI\LogFiles");
                    })

            };
        }
       
        public static List<BloatwareItem> GetBloatwareItems()
        {
            return new List<BloatwareItem>
            {
                new BloatwareItem(Lang.T("B_Cortana_Name", "Cortana (Remnants)"), "Microsoft.549981C3F5F10",
                    Lang.T("B_Cortana_Desc", "Obsolete Microsoft AI running in the background, collecting voice and search data."), false, false),
                new BloatwareItem(Lang.T("B_Xbox_Name", "Xbox Game Bar & Apps"), "Microsoft.XboxApp",
                    Lang.T("B_Xbox_Desc", "Constantly runs in the background, monitors the screen (Game DVR), and consumes RAM."), false, false),
                new BloatwareItem(Lang.T("B_XboxOverlay_Name", "Xbox Gaming Overlay"), "Microsoft.XboxGamingOverlay",
                    Lang.T("B_XboxOverlay_Desc", "Background process monitoring keystrokes (Win+G), generates unnecessary telemetry."), false, false),
                new BloatwareItem(Lang.T("B_Phone_Name", "Phone Link"), "Microsoft.YourPhone",
                    Lang.T("B_Phone_Desc", "Silently syncs SMS and notifications between PC and phone via Microsoft cloud."), false, false),
                new BloatwareItem(Lang.T("B_GetHelp_Name", "Get Help"), "Microsoft.GetHelp",
                    Lang.T("B_GetHelp_Desc", "Web-based Microsoft Support app sending usage statistics to the company."), false, false),
                new BloatwareItem(Lang.T("B_GetStarted_Name", "Get Started"), "Microsoft.Getstarted",
                    Lang.T("B_GetStarted_Desc", "Ad-based 'Tutorial' app pushing Microsoft Edge and Office 365 usage."), false, false),
                new BloatwareItem(Lang.T("B_Solitaire_Name", "Microsoft Solitaire"), "Microsoft.MicrosoftSolitaireCollection",
                    Lang.T("B_Solitaire_Desc", "Card game loaded with telemetry and pop-up ads (Xbox Live integration)."), false, false),
                new BloatwareItem(Lang.T("B_Weather_Name", "Bing Weather"), "Microsoft.BingWeather",
                    Lang.T("B_Weather_Desc", "Constantly pings location (GPS/IP) and shares data with the Bing network."), false, false),
                new BloatwareItem(Lang.T("B_Maps_Name", "Windows Maps"), "Microsoft.WindowsMaps",
                    Lang.T("B_Maps_Desc", "Downloads map updates in the background and logs location data."), false, false),
                new BloatwareItem(Lang.T("B_Feedback_Name", "Feedback Hub"), "Microsoft.WindowsFeedbackHub",
                    Lang.T("B_Feedback_Desc", "App responsible for the annoying 'How likely are you to recommend Windows?' pop-ups."), false, false),
                new BloatwareItem(Lang.T("B_Mail_Name", "Mail and Calendar"), "microsoft.windowscommunicationsapps",
                    Lang.T("B_Mail_Desc", "Syncs email account passwords and contents through Microsoft servers (cloud)."), false, false),
                new BloatwareItem(Lang.T("B_Skype_Name", "Skype (Native Appx)"), "Microsoft.SkypeApp",
                    Lang.T("B_Skype_Desc", "Runs in the background wasting bandwidth and memory even if unused."), false, false),
                new BloatwareItem(Lang.T("B_Zune_Name", "Zune Music & Video"), "Microsoft.ZuneVideo",
                    Lang.T("B_Zune_Desc", "Obsolete media player (Groove Music) sending playback statistics."), false, false),
                new BloatwareItem(Lang.T("B_OfficeHub_Name", "Office Hub (Ads)"), "Microsoft.MicrosoftOfficeHub",
                    Lang.T("B_OfficeHub_Desc", "Pushes Office 365 subscription ads in the Start menu and notifications."), false, false),
                new BloatwareItem(Lang.T("B_BingNews_Name", "Bing News"), "Microsoft.BingNews",
                    Lang.T("B_BingNews_Desc", "Steals background bandwidth to download news and profiles reading habits."), false, false),
                new BloatwareItem(Lang.T("B_Clipchamp_Name", "Clipchamp (Cloud Editor)"), "Clipchamp.Clipchamp",
                    Lang.T("B_Clipchamp_Desc", "Uploads all private videos to Microsoft servers for rendering."), false, false),
                new BloatwareItem(Lang.T("B_Paint3D_Name", "Paint 3D"), "Microsoft.Paint3D",
                    Lang.T("B_Paint3D_Desc", "Unnecessary resource-heavy 3D program containing telemetry."), false, false),
                new BloatwareItem(Lang.T("B_3DViewer_Name", "3D Viewer"), "Microsoft.Microsoft3DViewer",
                    Lang.T("B_3DViewer_Desc", "Rarely used native app taking up space and logging usage."), false, false),

                new BloatwareItem(Lang.T("B_CCleaner_Name", "CCleaner (Avast Adware)"), "CCleaner",
                    Lang.T("B_CCleaner_Desc", "Performs aggressive telemetry (Active Monitoring) and background running since Avast acquisition."), true, false),
                new BloatwareItem(Lang.T("B_IObit_Name", "IObit Advanced SystemCare"), "Advanced SystemCare",
                    Lang.T("B_IObit_Desc", "Snake Oil software: tries to sell paid versions with fake alerts, deeply embeds in the system."), true, false),
                new BloatwareItem(Lang.T("B_DriverB_Name", "Driver Booster (IObit)"), "Driver Booster",
                    Lang.T("B_DriverB_Desc", "Often installs incorrect/unofficial drivers causing BSODs, full of ads."), true, false),
                new BloatwareItem(Lang.T("B_DriverE_Name", "Driver Easy"), "Driver Easy",
                    Lang.T("B_DriverE_Desc", "Artificially slows downloads to push PRO versions. Adware and data collector."), true, false),
                new BloatwareItem(Lang.T("B_Avast_Name", "Avast Free Antivirus"), "Avast Free Antivirus",
                    Lang.T("B_Avast_Desc", "Proven history of selling full browsing histories (Jumpshot scandal). Severe privacy risk."), true, false),
                new BloatwareItem(Lang.T("B_AVG_Name", "AVG AntiVirus"), "AVG AntiVirus",
                    Lang.T("B_AVG_Desc", "Owned by Avast, uses the same spying engine and aggressive pop-up ads."), true, false),
                new BloatwareItem(Lang.T("B_McAfee_Name", "McAfee WebAdvisor / Security Scan"), "McAfee",
                    Lang.T("B_McAfee_Desc", "Sneakily installs with other programs (e.g., Adobe Reader), slows browsing unnecessarily."), true, false),
                new BloatwareItem(Lang.T("B_Opera_Name", "Opera Browser / Opera GX"), "Opera",
                    Lang.T("B_Opera_Desc", "Owned by a Chinese consortium, performs aggressive data collection and ad profiling."), true, false),
                new BloatwareItem(Lang.T("B_uTorrent_Name", "uTorrent / BitTorrent (Adware)"), "uTorrent",
                    Lang.T("B_uTorrent_Desc", "Previously installed secret crypto-miners. Full of tracking codes and ads."), true, false),
                new BloatwareItem(Lang.T("B_WebComp_Name", "Web Companion (Lavasoft)"), "Web Companion",
                    Lang.T("B_WebComp_Desc", "Browser Hijacker routing all searches through its own servers."), true, false),

                new BloatwareItem(Lang.T("B_Lenovo_Name", "Lenovo Vantage (OEM Telemetry)"), "Lenovo Vantage",
                    Lang.T("B_Lenovo_Desc", "Factory spyware sending daily hardware and software usage data to the manufacturer."), true, false),
                new BloatwareItem(Lang.T("B_Dell_Name", "Dell SupportAssist (OEM Telemetry)"), "Dell SupportAssist",
                    Lang.T("B_Dell_Desc", "Notorious for severe security flaws, runs constantly with admin rights in background."), true, false),
                new BloatwareItem(Lang.T("B_HP_Name", "HP Support Assistant (OEM Telemetry)"), "HP Support Assistant",
                    Lang.T("B_HP_Desc", "Unnecessary resource usage and regular illicit data leakage to HP servers."), true, false),

                new BloatwareItem(Lang.T("B_TikTok_Name", "TikTok (Auto-Install)"), "TikTok",
                    Lang.T("B_TikTok_Desc", "Chinese data collector, often secretly installed by Windows to the Start menu."), false, false),
                new BloatwareItem(Lang.T("B_Spotify_Name", "Spotify (Auto-Install)"), "SpotifyAB.SpotifyMusic",
                    Lang.T("B_Spotify_Desc", "Installs unsolicited, stays in background at launch, eats RAM and tracks activity."), false, false),
                new BloatwareItem(Lang.T("B_Netflix_Name", "Netflix (Auto-Install)"), "4DF9E0F8.Netflix",
                    Lang.T("B_Netflix_Desc", "Pre-installed bloatware with unjustified background DRM processes."), false, false),
                new BloatwareItem(Lang.T("B_Disney_Name", "Disney+ (Auto-Install)"), "Disney",
                    Lang.T("B_Disney_Desc", "Unsolicited sponsored app tracking device usage."), false, false),
                new BloatwareItem(Lang.T("B_Insta_Name", "Instagram (Auto-Install)"), "Instagram",
                    Lang.T("B_Insta_Desc", "Meta (Facebook) tracking Trojan horse, auto-installed by Windows."), false, false),
                new BloatwareItem(Lang.T("B_Norton_Name", "Norton Security / 360 (OEM)"), "Norton",
                    Lang.T("B_Norton_Desc", "Resource sinkhole. Pre-installed on many laptops. Even contained a crypto miner (Norton Crypto)!"), true, false),

                new BloatwareItem(Lang.T("B_OneDrive_Name", "Microsoft OneDrive (Full Removal)"), "OneDrive",
                    Lang.T("B_OneDrive_Desc", "Indexes and uploads all local files to the cloud. Heavily slows down Windows Explorer."), true, false),
                new BloatwareItem(Lang.T("B_Teams_Name", "Microsoft Teams (Built-in)"), "Teams",
                    Lang.T("B_Teams_Desc", "Starts automatically on every boot, hogs 300-500 MB RAM even if never used."), false, false),
                new BloatwareItem(Lang.T("B_LinkedIn_Name", "LinkedIn (Auto-Install)"), "LinkedInforWindows",
                    Lang.T("B_LinkedIn_Desc", "Unsolicited app forced by Microsoft, scanning connections in the background."), false, false),
                new BloatwareItem(Lang.T("B_WhatsApp_Name", "WhatsApp (Auto-Install)"), "WhatsAppDesktop",
                    Lang.T("B_WhatsApp_Desc", "Meta app using huge amounts of memory (Electron app) and accessing contacts."), false, false),
                
                // --- ÚJ SZEMÉT-APPOK ---
                new BloatwareItem(Lang.T("B_DevHome_Name", "Windows Dev Home"), "Microsoft.Windows.DevHome",
                    Lang.T("B_DevHome_Desc", "Aggressively installing, memory-hogging, unnecessary analytics software of Win11."), false, false),
                new BloatwareItem(Lang.T("B_Copilot_Name", "Copilot Package (Native App)"), "Microsoft.Windows.Ai.Copilot.Provider",
                    Lang.T("B_Copilot_Desc", "Physical app package of Copilot AI. Removal deletes it permanently from disk."), false, false),
                new BloatwareItem(Lang.T("B_MRPortal_Name", "Mixed Reality Portal"), "Microsoft.MixedReality.Portal",
                    Lang.T("B_MRPortal_Desc", "Microsoft's VR software monitoring VR devices in background and wasting space."), false, false),
                new BloatwareItem(Lang.T("B_NewOutlook_Name", "New Outlook (Ad-based Web App)"), "Microsoft.OutlookForWindows",
                    Lang.T("B_NewOutlook_Desc", "Web wrapper replacing Mail app, full of ads, syncing 3rd party (e.g., Gmail) emails/passwords to Microsoft cloud."), false, false),
                new BloatwareItem(Lang.T("B_PCManager_Name", "Microsoft PC Manager"), "Microsoft.PCManager",
                    Lang.T("B_PCManager_Desc", "Microsoft's 'CCleaner' clone. Runs in background, aggressively pushing Edge and Bing usage."), false, false),
                new BloatwareItem(Lang.T("B_WebExp_Name", "Windows Web Experience Pack"), "MicrosoftWindows.Client.WebExperience",
                    Lang.T("B_WebExp_Desc", "Powers the News & Weather (Widgets) board on the taskbar, consuming internet and RAM."), false, false),
                new BloatwareItem(Lang.T("B_FB_Name", "Facebook & Messenger (Auto-Install)"), "Facebook",
                    Lang.T("B_FB_Desc", "Meta's data collection apps often secretly pre-installed by Windows 11."), false, false),
                new BloatwareItem(Lang.T("B_Prime_Name", "Amazon Prime Video (Auto-Install)"), "AmazonVideo",
                    Lang.T("B_Prime_Desc", "Sponsored, unsolicited streaming app wasting disk space."), false, false),
                new BloatwareItem(Lang.T("B_Avira_Name", "Avira Antivirus (Adware)"), "Avira",
                    Lang.T("B_Avira_Desc", "Like Avast, installs aggressive ads and unwanted paid 'optimizer' modules."), true, false),
                new BloatwareItem(Lang.T("B_QuickAssist_Name", "Quick Assist"), "MicrosoftCorporationII.QuickAssist",
                    Lang.T("B_QuickAssist_Desc", "Built-in screen sharing often used by tech-support scammers to hijack your PC. Better remove it."), false, false),
                new BloatwareItem(Lang.T("B_Family_Name", "Microsoft Family Safety"), "Microsoft.Family",
                    Lang.T("B_Family_Desc", "Family control app monitoring and logging app usage times and web searches at system level."), false, false)
            };
        }

    }
}