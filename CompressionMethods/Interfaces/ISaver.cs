using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CompressionMethods.Interfaces
{
    public interface ISaver
    {
        public string SavedFilePath { get; }
        public void SaveFile(string originalFullPath, byte[] compressed);
    }
}
