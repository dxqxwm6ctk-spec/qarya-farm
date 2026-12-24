using System;
using System.IO;
using UnityEngine;

namespace Qarya
{
    public static class SaveFile
    {
        public static string FileName = "farm.json";
        static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static FarmState Load()
        {
            if (!File.Exists(FilePath)) return null;
            try
            {
                return JsonUtility.FromJson<FarmState>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                // Keep the unreadable file for inspection instead of overwriting it.
                Debug.LogError($"Save could not be read, starting fresh: {e}");
                File.Copy(FilePath, FilePath + ".bad", true);
                return null;
            }
        }

        public static void Write(FarmState state)
        {
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(state));
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
            else File.Move(temp, FilePath);
        }

        public static void Delete() => File.Delete(FilePath);
    }
}
