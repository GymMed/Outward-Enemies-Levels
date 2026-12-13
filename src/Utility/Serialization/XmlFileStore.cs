using System;
using System.IO;
using System.Xml.Serialization;

namespace OutwardEnemiesLevels.Utility.Serialization
{
    public static class XmlFileStore
    {
        public static bool Save<T>(string path, T data) where T : class
        {
            if (string.IsNullOrEmpty(path) || data == null)
                return false;

            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                XmlSerializer serializer = new XmlSerializer(typeof(T));
                using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    serializer.Serialize(stream, data);
                }
                return true;
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"XmlFileStore@Save failed path='{path}': {ex.Message}");
                return false;
            }
        }

        public static T Load<T>(string path) where T : class
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(T));
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    return serializer.Deserialize(stream) as T;
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"XmlFileStore@Load failed path='{path}': {ex.Message}");
                return null;
            }
        }
    }
}
