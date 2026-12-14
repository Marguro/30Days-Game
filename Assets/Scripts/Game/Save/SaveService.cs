using System;
using System.IO;
using UnityEngine;

namespace ThirtyDays.Save
{
    /// <summary>
    /// Writes and reads one text file without ever leaving it half written: the new text goes to a
    /// temporary file that then replaces the old one, and the old one is kept as a backup.
    /// File errors are logged and returned, never thrown.
    /// </summary>
    public class SaveService
    {
        private readonly string path;

        public SaveService(string path)
        {
            this.path = path;
        }

        private string Temp => path + ".tmp";
        private string Backup => path + ".bak";

        public bool Exists => File.Exists(path) || File.Exists(Backup);

        public bool Write(string content)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(Temp, content);

                if (!File.Exists(path))
                {
                    File.Move(Temp, path);
                    return true;
                }

                try
                {
                    File.Replace(Temp, path, Backup);
                }
                catch (PlatformNotSupportedException)
                {
                    File.Copy(path, Backup, true);
                    File.Copy(Temp, path, true);
                    File.Delete(Temp);
                }

                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not save {path}: {e.Message}");
                return false;
            }
        }

        /// <summary>The main file, or null if it is missing or unreadable.</summary>
        public string Read() => ReadFile(path);

        /// <summary>The version before the last write, or null.</summary>
        public string ReadBackup() => ReadFile(Backup);

        /// <summary>Keeps a copy of the main file under another name, so it can't be lost by writing over it.</summary>
        public void SetAside(string suffix)
        {
            try
            {
                if (File.Exists(path))
                    File.Copy(path, path + suffix, true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not copy {path}: {e.Message}");
            }
        }

        public void Delete()
        {
            // Nothing to delete before the first save, and File.Delete would complain about the folder.
            if (!Directory.Exists(Path.GetDirectoryName(path)))
                return;

            try
            {
                File.Delete(path);
                File.Delete(Backup);
                File.Delete(Temp);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not delete {path}: {e.Message}");
            }
        }

        private static string ReadFile(string file)
        {
            try
            {
                return File.Exists(file) ? File.ReadAllText(file) : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not read {file}: {e.Message}");
                return null;
            }
        }
    }
}
