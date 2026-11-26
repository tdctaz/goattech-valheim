using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ValheimDanish
{
    internal static class Coverage
    {
        private const int Listed = 10;

        private static readonly HashSet<string> ConsoleTables = new HashSet<string>
        {
            "localization_ps",
            "localization_xbox",
            "localization_switch",
        };

        private static readonly string[] SkippedPrefixes = { "language_", "playstation_", "OLD " };

        private sealed class GameString
        {
            internal string Key;
            internal string Table;
            internal string English;
            internal bool HasDanish;
        }

        internal static void Report(Localization localization, List<Translation> mod, Stopwatch watch)
        {
            List<GameString> game = GameStrings(localization);
            Dictionary<string, GameString> byKey = game.ToDictionary(g => g.Key);

            Dictionary<string, Translation> ours = new Dictionary<string, Translation>();
            List<string> duplicates = new List<string>();
            foreach (Translation translation in mod)
            {
                if (ours.ContainsKey(translation.Key))
                {
                    duplicates.Add(translation.Key);
                }

                ours[translation.Key] = translation;
            }

            List<Translation> applied = ours.Values.Where(t => t.Danish.Length > 0).ToList();
            List<string> stale = applied
                .Where(t => byKey.TryGetValue(t.Key, out GameString g) && Translations.Normalize(g.English) != t.English)
                .Select(t => t.Key)
                .ToList();
            List<string> gone = applied.Where(t => !byKey.ContainsKey(t.Key)).Select(t => t.Key).ToList();
            int english = game.Count(g => Wanted(g) && !(ours.TryGetValue(g.Key, out Translation t) && t.Danish.Length > 0));

            StringBuilder line = new StringBuilder();
            line.Append($"{Translations.Language}: {applied.Count} translation(s) from this mod applied, ");
            line.Append($"{english} string(s) still show in English, checked in {watch.ElapsedMilliseconds} ms.");
            Append(line, stale, "made for English text the game has since changed");
            Append(line, gone, "for keys the game no longer has");
            Append(line, duplicates, "listed more than once, the last one wins");

            if (stale.Count + gone.Count + duplicates.Count > 0)
            {
                Plugin.Log.LogWarning(line.ToString());
            }
            else
            {
                Plugin.Log.LogInfo(line.ToString());
            }

#if DEBUG_TOOLS
            WriteWorklist(game, ours);
#endif
        }

        private static void Append(StringBuilder line, List<string> keys, string what)
        {
            if (keys.Count == 0)
            {
                return;
            }

            string shown = string.Join(", ", keys.Take(Listed));
            string more = keys.Count > Listed ? $" and {keys.Count - Listed} more" : "";
            line.Append($" {keys.Count} translation(s) {what}: {shown}{more}.");
        }

        private static bool Wanted(GameString g)
        {
            return !g.HasDanish &&
                   !ConsoleTables.Contains(g.Table) &&
                   !SkippedPrefixes.Any(prefix => g.Key.StartsWith(prefix, StringComparison.Ordinal)) &&
                   !g.English.Contains("UNUSED") &&
                   g.English.Any(char.IsLetter);
        }

        private static List<GameString> GameStrings(Localization localization)
        {
            List<GameString> ordered = new List<GameString>();
            Dictionary<string, GameString> byKey = new Dictionary<string, GameString>();

            foreach (TextAsset table in Localization.m_localizationSettings.Localizations)
            {
                if (table == null)
                {
                    continue;
                }

                StringReader reader = new StringReader(table.text);
                int column = Translations.Column(localization, (reader.ReadLine() ?? "").Split(','), Translations.Language);
                if (column == -1)
                {
                    continue;
                }

                foreach (List<string> row in localization.DoQuoteLineSplit(reader))
                {
                    if (row.Count <= column || row[0].Length == 0 || row[0].StartsWith("//", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!byKey.TryGetValue(row[0], out GameString entry))
                    {
                        entry = new GameString { Key = row[0] };
                        byKey[row[0]] = entry;
                        ordered.Add(entry);
                    }

                    string danish = row[column].Trim();
                    entry.Table = table.name;
                    entry.English = row[1];
                    entry.HasDanish = danish.Length > 0 && danish[0] != '\r';
                }
            }

            return ordered;
        }

#if DEBUG_TOOLS
        private static void WriteWorklist(List<GameString> game, Dictionary<string, Translation> ours)
        {
            string path = Path.Combine(BepInEx.Paths.ConfigPath, "valheim.danish.worklist.csv");
            StringBuilder csv = new StringBuilder("key,English,Danish\n");
            int rows = 0;
            foreach (GameString g in game)
            {
                ours.TryGetValue(g.Key, out Translation translation);
                string danish = translation?.Danish ?? "";
                if (!Wanted(g) && danish.Length == 0)
                {
                    continue;
                }

                csv.Append(Quote(g.Key)).Append(',')
                    .Append(Quote(Translations.Normalize(g.English))).Append(',')
                    .Append(Quote(danish)).Append('\n');
                rows++;
            }

            File.WriteAllText(path, csv.ToString(), new UTF8Encoding(false));
            Plugin.Log.LogInfo($"Wrote a worklist of {rows} row(s) to {path}.");
        }

        private static string Quote(string text)
        {
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
#endif
    }
}
