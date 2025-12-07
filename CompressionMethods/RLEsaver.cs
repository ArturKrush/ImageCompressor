using System.IO;
using CompressionMethods.Interfaces;

namespace CompressionMethods
{
    public class RLEsaver : ISaver
    {
        public string SavedFilePath { get; private set; }
        public void SaveFile(string originalFullPath, byte[] compressed)
        {
            SavedFilePath = Path.Combine(
                    Path.GetDirectoryName(originalFullPath),
                    Path.GetFileNameWithoutExtension(originalFullPath) + ".rle");

            //saving compression result to the file
            File.WriteAllBytes(SavedFilePath, compressed);
        }
    }
}
