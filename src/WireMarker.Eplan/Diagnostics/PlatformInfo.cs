using System;
using System.Diagnostics;
using System.Reflection;

namespace WireMarker.Eplan.Diagnostics
{
    /// <summary>Сведения о версии платформы EPLAN и сборки Add-in.</summary>
    public static class PlatformInfo
    {
        public const string NotAvailable = "н/д";

        public static string GetVersion()
        {
            try
            {
                // Версия процесса EPLAN (EPLAN.exe) — без создания EplApplication внутри EPLAN.
                Process process = Process.GetCurrentProcess();
                if (process.MainModule != null && process.MainModule.FileVersionInfo != null)
                {
                    FileVersionInfo info = process.MainModule.FileVersionInfo;
                    if (!string.IsNullOrWhiteSpace(info.ProductVersion))
                    {
                        return info.ProductVersion;
                    }

                    if (!string.IsNullOrWhiteSpace(info.FileVersion))
                    {
                        return info.FileVersion;
                    }
                }
            }
            catch
            {
                // Версия недоступна.
            }

            return NotAvailable;
        }

        public static string GetAddInVersion()
        {
            Assembly assembly = typeof(PlatformInfo).Assembly;
            string location = null;
            try
            {
                location = assembly.Location;
            }
            catch
            {
            }

            if (!string.IsNullOrEmpty(location))
            {
                try
                {
                    FileVersionInfo info = FileVersionInfo.GetVersionInfo(location);
                    if (!string.IsNullOrWhiteSpace(info.FileVersion))
                    {
                        return info.FileVersion;
                    }
                }
                catch
                {
                }
            }

            Version version = assembly.GetName().Version;
            return version == null ? NotAvailable : version.ToString();
        }
    }
}
