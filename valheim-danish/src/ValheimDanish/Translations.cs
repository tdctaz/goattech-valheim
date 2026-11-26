using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace ValheimDanish
{
    internal sealed class Translation
    {
        internal string Key;
        internal string English;
        internal string Danish;
    }

    internal static class Translations
    {
        internal const string Language = Localization.LocalizationConstants.Danish;
        private const string Resource = "Danish.csv";

        private static List<Translation> _all;

        internal static void Apply(Localization localization, string language)
        {
            if (language != Language)
            {
                return;
            }

            Stopwatch watch = Stopwatch.StartNew();
            List<Translation> all = Load(localization);
            foreach (Translation translation in all)
            {
                if (translation.Danish.Length > 0)
                {
                    localization.AddWord(translation.Key, translation.Danish);
                }
            }

            localization.m_cache.EvictAll();
            Coverage.Report(localization, all, watch);
        }

        internal static string Normalize(string text)
        {
            return text.Replace("\r\n", "\n").Trim();
        }

        internal static int Column(Localization localization, string[] header, string language)
        {
            return Array.FindIndex(header, name => localization.StripCitations(name).Trim() == language);
        }

        private static List<Translation> Load(Localization localization)
        {
            if (_all != null)
            {
                return _all;
            }

            string text;
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(Resource))
            using (StreamReader reader = new StreamReader(stream))
            {
                text = reader.ReadToEnd();
            }

            _all = Parse(localization, text);
            return _all;
        }

        private static List<Translation> Parse(Localization localization, string text)
        {
            List<Translation> list = new List<Translation>();
            StringReader reader = new StringReader(text);
            string[] header = (reader.ReadLine() ?? "").Split(',');
            int english = Column(localization, header, "English");
            int danish = Column(localization, header, Language);
            if (english == -1 || danish == -1)
            {
                Plugin.Log.LogError($"{Resource} needs an English and a {Language} column, and has: {string.Join(",", header)}");
                return list;
            }

            foreach (List<string> row in localization.DoQuoteLineSplit(reader))
            {
                if (row.Count <= Math.Max(english, danish) || row[0].Length == 0 ||
                    row[0].StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                list.Add(new Translation
                {
                    Key = row[0],
                    English = Normalize(row[english]),
                    Danish = Normalize(row[danish]),
                });
            }

            return list;
        }
    }
}
