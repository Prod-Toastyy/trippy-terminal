using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TrippyTerminal
{
    public class UpdateCheckResult
    {
        public bool Success;
        public bool UpdateAvailable;
        public string LatestTag;
        public string LatestVersion;
        public string DownloadUrl;
        public string Error;
    }

    public static class AutoUpdater
    {
        private const string LatestReleaseUrl = "https://github.com/Prod-Toastyy/trippy-terminal/releases/latest";
        private const string DownloadUrlTemplate = "https://github.com/Prod-Toastyy/trippy-terminal/releases/download/{0}/trippy-terminal.exe";

        public static UpdateCheckResult CheckForUpdate()
        {
            UpdateCheckResult res = new UpdateCheckResult();
            try
            {
                if (!NetworkInterface.GetIsNetworkAvailable())
                {
                    res.Success = false;
                    res.Error = "No internet connection.";
                    return res;
                }

                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(LatestReleaseUrl);
                req.Method = "GET";
                req.AllowAutoRedirect = true;
                req.Timeout = 3000;
                req.ReadWriteTimeout = 3000;
                req.UserAgent = "TrippyTerminal/" + ThemeManager.AppVersion;

                string finalUrl = null;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    if (resp.ResponseUri != null)
                    {
                        finalUrl = resp.ResponseUri.AbsoluteUri;
                    }
                }

                if (string.IsNullOrEmpty(finalUrl))
                {
                    res.Error = "No redirect URL returned.";
                    return res;
                }

                Match m = Regex.Match(finalUrl, @"/releases/tag/(v?\d+\.\d+(?:\.\d+)?(?:\.\d+)?)", RegexOptions.IgnoreCase);
                if (!m.Success)
                {
                    res.Error = "Could not parse latest release tag.";
                    return res;
                }

                string tag = m.Groups[1].Value;
                string remoteVerStr = tag.TrimStart('v', 'V');
                Version remoteVer = ParseVersionSafe(remoteVerStr);
                Version localVer = ParseVersionSafe(ThemeManager.AppVersion);

                res.Success = true;
                res.LatestTag = tag;
                res.LatestVersion = remoteVerStr;
                res.DownloadUrl = string.Format(DownloadUrlTemplate, tag);
                res.UpdateAvailable = (remoteVer != null && localVer != null && remoteVer > localVer);
                return res;
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Error = ex.Message;
                return res;
            }
        }

        public static string DownloadAndScheduleSwap(UpdateCheckResult info, bool relaunchGui, Action<string> onProgress)
        {
            if (info == null || !info.UpdateAvailable || string.IsNullOrEmpty(info.DownloadUrl))
            {
                return null;
            }

            string currentExe = Assembly.GetExecutingAssembly().Location;
            if (string.IsNullOrEmpty(currentExe) || !File.Exists(currentExe))
            {
                throw new Exception("Could not locate running executable path.");
            }

            // Verify we have write access to the install directory before downloading
            string installDir = Path.GetDirectoryName(currentExe);
            string probeFile = Path.Combine(installDir, ".trippy-update-test.tmp");
            try
            {
                File.WriteAllText(probeFile, "ok");
                File.Delete(probeFile);
            }
            catch
            {
                throw new Exception("Install folder is read-only; download manually from GitHub Releases.");
            }

            string tempExe = Path.Combine(Path.GetTempPath(), "trippy-terminal-" + info.LatestTag + ".exe");
            if (File.Exists(tempExe)) File.Delete(tempExe);

            if (onProgress != null) onProgress("Downloading Trippy Terminal " + info.LatestTag + "...");
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            using (WebClient wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "TrippyTerminal/" + ThemeManager.AppVersion);
                wc.DownloadFile(info.DownloadUrl, tempExe);
            }

            // Validate downloaded PE executable ('MZ' magic bytes and sensible size)
            FileInfo fi = new FileInfo(tempExe);
            if (!fi.Exists || fi.Length < 20480)
            {
                try { File.Delete(tempExe); } catch { }
                throw new Exception("Downloaded update appears incomplete.");
            }
            byte[] hdr = new byte[2];
            using (FileStream fs = File.OpenRead(tempExe))
            {
                fs.Read(hdr, 0, 2);
            }
            if (hdr[0] != 0x4D || hdr[1] != 0x5A) // 'M', 'Z'
            {
                try { File.Delete(tempExe); } catch { }
                throw new Exception("Downloaded file is not a valid Windows executable.");
            }

            // Update Installed Apps registry version if registered
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\TrippyTerminal", true))
                {
                    if (key != null) key.SetValue("DisplayVersion", info.LatestVersion);
                }
            }
            catch { }

            if (onProgress != null) onProgress("Installing " + info.LatestTag + " and restarting...");

            // Write a small PowerShell swapper script that waits for our PID to exit, swaps the exe, extracts new assets, and relaunches
            int pid = Process.GetCurrentProcess().Id;
            string swapScript = Path.Combine(Path.GetTempPath(), "trippy-swap-" + pid + ".ps1");
            string escapedTemp = tempExe.Replace("'", "''");
            string escapedDest = currentExe.Replace("'", "''");
            string relaunchLine = relaunchGui
                ? "Start-Process -FilePath '" + escapedDest + "' -ArgumentList '--no-update'\n"
                : "";

            string psBody =
                "$ErrorActionPreference = 'SilentlyContinue'\n" +
                "for ($i = 0; $i -lt 40; $i++) {\n" +
                "    if (-not (Get-Process -Id " + pid + " -ErrorAction SilentlyContinue)) { break }\n" +
                "    Start-Sleep -Milliseconds 250\n" +
                "}\n" +
                "for ($r = 0; $r -lt 10; $r++) {\n" +
                "    try {\n" +
                "        Copy-Item -LiteralPath '" + escapedTemp + "' -Destination '" + escapedDest + "' -Force -ErrorAction Stop\n" +
                "        break\n" +
                "    } catch {\n" +
                "        Start-Sleep -Milliseconds 300\n" +
                "    }\n" +
                "}\n" +
                "Remove-Item -LiteralPath '" + escapedTemp + "' -Force\n" +
                "Start-Process -FilePath '" + escapedDest + "' -ArgumentList '--reinstall-assets' -WindowStyle Hidden -Wait\n" +
                relaunchLine +
                "Remove-Item -LiteralPath $MyInvocation.MyCommand.Path -Force\n";

            File.WriteAllText(swapScript, psBody, new UTF8Encoding(false));

            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + swapScript + "\"");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            Process.Start(psi);

            return info.LatestTag;
        }

        private static Version ParseVersionSafe(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return null;
            try
            {
                string clean = v.Trim().TrimStart('v', 'V');
                string[] parts = clean.Split('.');
                if (parts.Length == 2) clean += ".0";
                return new Version(clean);
            }
            catch
            {
                return null;
            }
        }
    }
}
