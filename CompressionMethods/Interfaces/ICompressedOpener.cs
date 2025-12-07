using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace CompressionMethods.Interfaces
{
    public interface ICompressedOpener
    {
        public string FilePath { get; }
        public string FileName { get; }

        public void OpenCompressedFile();
    }
}
