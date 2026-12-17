using System;
using System.IO;
using EmberCovenant.Combat.Progression;
using UnityEngine;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// Keeps the party's progress in a small text file in Unity's persistent data folder
    /// (on Windows: %USERPROFILE%\AppData\LocalLow\&lt;company&gt;\&lt;product&gt;). The format lives in
    /// <see cref="SaveFormat"/>. Menu "Ember Covenant > Delete Saved Progress" starts over.
    /// </summary>
    public static class ProgressStore
    {
        public const string FileName = "ember-covenant-save.txt";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>
        /// Loads the saved party, or a new game if there is no save. An unreadable save is renamed to
        /// .bad (so nothing is lost) and a new game starts; <paramref name="notice"/> then says so.
        /// </summary>
        public static PartyProgress Load(out string notice)
        {
            notice = null;
            var path = FilePath;
            if (!File.Exists(path)) return PartyProgress.NewGame();
            try
            {
                return SaveFormat.Read(File.ReadAllText(path));
            }
            catch (Exception e) when (e is FormatException || e is IOException)
            {
                var bad = path + ".bad";
                try
                {
                    if (File.Exists(bad)) File.Delete(bad);
                    File.Move(path, bad);
                }
                catch (IOException) { }
                notice = $"The save file couldn't be read ({e.Message}). It was kept as {Path.GetFileName(bad)} and a new party started.";
                Debug.LogWarning("Ember Covenant: " + notice);
                return PartyProgress.NewGame();
            }
        }

        /// <summary>Writes to a temp file first, so a crash mid-write can't leave half a save.</summary>
        public static void Save(PartyProgress party)
        {
            var path = FilePath;
            var tmp = path + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(tmp, SaveFormat.Write(party));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
