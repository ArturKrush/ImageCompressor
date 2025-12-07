using CompressionMethods.Interfaces;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace CompressionMethods
{
    public class RLEopener : ICompressedOpener
    {
        public string FilePath { get; private set; }
        public string FileName { get; private set; }

        public void OpenCompressedFile()
        {
            var dlg = new OpenFileDialog { Filter = "Improved RLE files (*.rle)|*.rle" };
            if (dlg.ShowDialog() != true) return;

            FilePath = dlg.FileName;
            FileName = Path.GetFileName(FilePath);
        }
    }
}
