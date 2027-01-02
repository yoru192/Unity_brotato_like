using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.RunLogging;
using UnityEditor;
using UnityEngine;

namespace CodeBase.Editor.RunLogs
{
    /// <summary>
    /// Reads the run logs from Playtests/ in the project root (subfolders too) and writes there summary.md,
    /// fights.csv, waves.csv and choices.csv. The folder is in .gitignore: the repository is public, and these are other
    /// people's runs.
    /// </summary>
    public static class RunLogCompare
    {
        private const string FolderName = "Playtests";
        private const string PlayersFile = "players.txt";

        private static string PlaytestsFolder => Path.Combine(Path.GetDirectoryName(Application.dataPath), FolderName);

        [MenuItem("Tools/Duskward/Open run logs folder")]
        private static void OpenLogs() => RunLogFile.OpenFolder();

        [MenuItem("Tools/Duskward/Compare run logs")]
        private static void Compare()
        {
            string folder = PlaytestsFolder;
            Directory.CreateDirectory(folder);

            string[] files = Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories);
            if (files.Length == 0)
            {
                EditorUtility.DisplayDialog("Compare run logs", $"Поклади файли звітів (run_….json) у теку\n{folder}", "OK");
                EditorUtility.RevealInFinder(folder);
                return;
            }

            var summary = new RunLogSummary(ReadPlayers(Path.Combine(folder, PlayersFile)));
            foreach (string file in files.OrderBy(file => file, StringComparer.Ordinal))
                summary.Add(Path.GetFileName(file), Read(file));

            string report = Path.Combine(folder, "summary.md");
            Write(report, summary.ToMarkdown());
            Write(Path.Combine(folder, "fights.csv"), summary.FightsCsv());
            Write(Path.Combine(folder, "waves.csv"), summary.WavesCsv());
            Write(Path.Combine(folder, "choices.csv"), summary.ChoicesCsv());
            Debug.Log($"Run logs: {files.Length} files, see {report}");
            EditorUtility.RevealInFinder(report);
        }

        private static RunLogData Read(string file)
        {
            try
            {
                return RunLogFile.FromJson(File.ReadAllText(file));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Run logs: cannot read {file}. {e.Message}");
                return null;
            }
        }

        /// <summary>Optional names, one per line: "p-7f3a = я".</summary>
        private static Dictionary<string, string> ReadPlayers(string file)
        {
            var names = new Dictionary<string, string>();
            if (!File.Exists(file)) return names;

            foreach (string line in File.ReadAllLines(file))
            {
                int split = line.IndexOf('=');
                if (split > 0)
                    names[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
            }

            return names;
        }

        // With a byte order mark: spreadsheets need it to read Cyrillic.
        private static void Write(string file, string text) => File.WriteAllText(file, text, new UTF8Encoding(true));
    }
}
