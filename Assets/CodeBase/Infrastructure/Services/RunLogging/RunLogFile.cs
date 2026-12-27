using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using CodeBase.Data;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.RunLogging
{
    /// <summary>
    /// One JSON file per run in the player's own data folder. Nothing is sent anywhere, and the file holds no names,
    /// device ids or paths.
    /// </summary>
    public class RunLogFile
    {
        // Only values: a number right after a key and its colon.
        private static readonly Regex Fraction = new Regex(@"(?<="":\s*)-?\d+\.\d+(?:[eE][+-]?\d+)?", RegexOptions.Compiled);

        private readonly string _folder;

        public RunLogFile(string folder = null)
        {
            _folder = folder ?? Folder;
        }

        public static string Folder => System.IO.Path.Combine(Application.persistentDataPath, "RunLogs");

        /// <summary>File of the current run; null before <see cref="Begin"/>.</summary>
        public string Path { get; private set; }

        /// <summary>Picks a free file name for a new run: run_2026-12-26_1432_Archer_p-7f3a.json (UTC).</summary>
        public void Begin(RunLogData run, DateTime utcNow)
        {
            Directory.CreateDirectory(_folder);

            string name = string.Format(CultureInfo.InvariantCulture, "run_{0:yyyy-MM-dd_HHmm}_{1}_{2}", utcNow, run.hero,
                run.playerId);
            string path = System.IO.Path.Combine(_folder, name + ".json");
            // Two runs can start within one minute (Restart).
            for (int i = 2; File.Exists(path); i++)
                path = System.IO.Path.Combine(_folder, $"{name}_{i}.json");
            Path = path;
        }

        /// <summary>Through a temporary file: a crash in the middle leaves the previous save.</summary>
        public void Write(RunLogData run)
        {
            if (Path == null) return;

            string temporary = Path + ".tmp";
            File.WriteAllText(temporary, ToJson(run), new UTF8Encoding(false));
            if (!File.Exists(Path))
            {
                File.Move(temporary, Path);
                return;
            }

            try
            {
                File.Replace(temporary, Path, null);
            }
            catch (IOException)
            {
                // Some disks cannot swap files, and an antivirus can hold one for a moment.
                File.Copy(temporary, Path, true);
                File.Delete(temporary);
            }
        }

        /// <summary>Readable JSON with fractions rounded to two digits.</summary>
        public static string ToJson(RunLogData run) =>
            Fraction.Replace(JsonUtility.ToJson(run, true), match =>
                double.Parse(match.Value, CultureInfo.InvariantCulture).ToString("0.0#", CultureInfo.InvariantCulture));

        public static RunLogData FromJson(string json) => JsonUtility.FromJson<RunLogData>(json);

        /// <summary>Opens the folder with the logs in the system's file manager.</summary>
        public static void OpenFolder()
        {
            string folder = Folder;
            Directory.CreateDirectory(folder);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            Application.OpenURL("file:///" + folder);
#else
            Application.OpenURL("file://" + Uri.EscapeUriString(folder));
#endif
        }
    }
}
