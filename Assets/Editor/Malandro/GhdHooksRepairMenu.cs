using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Malandro.Editor
{
    /// <summary>
    /// Repara hooks de GitHub Desktop / Cursor (shebang WSL) a demanda.
    /// Solo Windows (#if UNITY_EDITOR_WIN). No requiere objeto de escena.
    /// </summary>
    public static class GhdHooksRepairMenu
    {
        public const string MenuPath = "Malandro/Reparar hooks de Git (GitHub Desktop)";

#if UNITY_EDITOR_WIN
        [MenuItem(MenuPath, false, 200)]
        public static void RepairHooks()
        {
            string scriptPath;
            string missingHint;
            if (!TryResolveScript(out scriptPath, out missingHint))
            {
                EditorUtility.DisplayDialog(
                    "Malandro — Hooks de Git",
                    missingHint,
                    "OK");
                Debug.LogWarning(missingHint);
                return;
            }

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string output;
            int exitCode;
            string error;
            bool started = RunHiddenPowerShell(scriptPath, repoRoot, out exitCode, out output, out error);

            if (started && exitCode == 0)
            {
                string msg = "Hooks reparados.\n\n"
                    + "Script: " + scriptPath + "\n"
                    + "Si GitHub Desktop fallaba por WSL/bash, probá commitear de nuevo.";
                EditorUtility.DisplayDialog("Malandro — Hooks de Git", msg, "OK");
                Debug.Log("Malandro GHD hooks: OK\n" + TrimForLog(output));
                return;
            }

            string fail = "No se pudieron reparar los hooks.\n\n"
                + "Exit: " + exitCode + "\n"
                + (string.IsNullOrEmpty(error) ? TrimForLog(output) : TrimForLog(error));
            EditorUtility.DisplayDialog("Malandro — Hooks de Git", fail, "OK");
            Debug.LogError("Malandro GHD hooks: FAIL\n" + fail);
        }

        [MenuItem(MenuPath, true)]
        public static bool RepairHooksValidate()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static bool TryResolveScript(out string scriptPath, out string missingHint)
        {
            scriptPath = null;
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string homeScript = Path.Combine(home, ".kuarenta", "ensure-ghd-hooks.ps1");
            string toolsScript = Path.GetFullPath(
                Path.Combine(Application.dataPath, "..", "Tools", "ensure-ghd-hooks.ps1"));

            if (File.Exists(homeScript))
            {
                scriptPath = homeScript;
                missingHint = null;
                return true;
            }

            if (File.Exists(toolsScript))
            {
                scriptPath = toolsScript;
                missingHint = null;
                return true;
            }

            missingHint =
                "No encontré ensure-ghd-hooks.ps1.\n\n"
                + "Creá o copiá el script a:\n"
                + "  " + homeScript + "\n"
                + "o asegurate de tener:\n"
                + "  " + toolsScript + "\n\n"
                + "Luego: Malandro > Reparar hooks de Git (GitHub Desktop).";
            return false;
        }

        private static bool RunHiddenPowerShell(
            string scriptPath,
            string repoRoot,
            out int exitCode,
            out string standardOutput,
            out string standardError)
        {
            exitCode = -1;
            standardOutput = string.Empty;
            standardError = string.Empty;

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden"
                    + " -File \"" + scriptPath + "\""
                    + " -RepoRoot \"" + repoRoot + "\""
                    + " -SkipWatchdog",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = repoRoot
            };

            try
            {
                using (Process process = Process.Start(psi))
                {
                    if (process == null)
                    {
                        standardError = "No se pudo iniciar powershell.exe.";
                        return false;
                    }

                    string stdout = process.StandardOutput.ReadToEnd();
                    string stderr = process.StandardError.ReadToEnd();
                    if (!process.WaitForExit(120000))
                    {
                        try { process.Kill(); } catch { /* ignore */ }
                        standardError = "Timeout (120s) ejecutando ensure-ghd-hooks.ps1.";
                        return false;
                    }

                    exitCode = process.ExitCode;
                    standardOutput = stdout ?? string.Empty;
                    standardError = stderr ?? string.Empty;
                    return true;
                }
            }
            catch (Exception ex)
            {
                standardError = ex.Message;
                return false;
            }
        }

        private static string TrimForLog(string text)
        {
            if (string.IsNullOrEmpty(text)) return "(sin salida)";
            text = text.Trim();
            const int max = 4000;
            if (text.Length <= max) return text;
            return text.Substring(0, max) + "\n…(truncado)";
        }
#endif
    }
}
