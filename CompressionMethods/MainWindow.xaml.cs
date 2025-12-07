using CompressionMethods.Interfaces;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CompressionMethods
{
    /*Logic of window-application,
    which is the same for all compression algorithms*/
    public partial class MainWindow : Window
    {
        private byte[] originalPixels;
        private int width;
        private int height;
        private string originalFullPath = string.Empty;
        private string originalFileName = string.Empty;

        private IImageCompressor compressor;
        private ISaver saver;
        private ICompressedOpener opener;

        public MainWindow()
        {
            InitializeComponent();

            /*If the compression algorithm won't be choosen explicitly,
            Improved RLE is used by default*/
            AlgorithmCombo.SelectedIndex = 0;
            compressor = new ImprovedRleCompressor();
        }

        //Function for information output in log window
        private void Log(string text)
        {
            LogBox.AppendText(text + "\n");
            LogBox.ScrollToEnd();
        }

        //Handler of algorithm selection
        private void AlgorithmCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (AlgorithmCombo.SelectedItem is System.Windows.Controls.ComboBoxItem selected)
            {
                string algorithm = selected.Content.ToString();

                switch (algorithm)
                {
                    case "Improved RLE":
                        compressor = new ImprovedRleCompressor();
                        saver = new RLEsaver();
                        opener = new RLEopener();
                        break;
                    // In future there will be other algorithms:
                    // case "LZW":
                    //     compressor = new LzwCompressor();
                    //     break;
                    default:
                        compressor = new ImprovedRleCompressor();
                        break;
                }

                Log($"Selected algorithm: {algorithm}");
            }
        }

        //Function for loading original image via file explorer
        private void LoadImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Bitmap files (*.bmp)|*.bmp" };
            if (dlg.ShowDialog() != true) return;

            originalFullPath = dlg.FileName;
            originalFileName = Path.GetFileName(originalFullPath);

            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(originalFullPath);
                bmp.EndInit();
                bmp.Freeze();

                width = bmp.PixelWidth;
                height = bmp.PixelHeight;

                //converting pixel format of BMP-image to Bgr24 for sure
                var converted = new FormatConvertedBitmap(bmp, PixelFormats.Bgr24, null, 0);
                int stride = width * 3;
                originalPixels = new byte[stride * height];
                converted.CopyPixels(originalPixels, stride, 0); /*coping image bytes of pixels
                without header and paddings*/

                OriginalImage.Source = converted;

                //output of original image properties
                long fileSize = new FileInfo(originalFullPath).Length;
                LogBox.AppendText("=======\n");
                Log($"Loaded: {originalFileName}");
                Log($"Resolution: {width}×{height}");
                Log($"File size: {fileSize} bytes");
                Log($"Pixel bytes: {originalPixels.Length} bytes");
                LogBox.AppendText("=======\n");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load image: " + ex.Message);
                Log($"Load failed: {ex.Message}");
            }
        }

        //"Compress" button pressing handler
        private void Compress_Click(object sender, RoutedEventArgs e)
        {
            if (originalPixels == null)
            {
                MessageBox.Show("Please load a BMP image first.");
                return;
            }
            if (compressor == null)
            {
                MessageBox.Show("Please select a compression algorithm.");
                return;
            }

            try
            {
                Log($"Compressing file: {originalFileName}");

                var sw = Stopwatch.StartNew(); //starting timer
                byte[] compressed = compressor.Compress(originalPixels, width, height);
                sw.Stop(); //stopping the timer after compression

                /*forming path for compressed file by the original full path
                extension and saving compression result to the file*/
                saver.SaveFile(originalFullPath, compressed);

                //calculating compression ratio
                double ratio = (double)originalPixels.Length / compressed.Length;

                //output compression process characteristics
                Log($"Compressed file saved as: {Path.GetFileName(saver.SavedFilePath)}");
                Log($"Compression time: {sw.ElapsedMilliseconds} ms");
                Log($"Compressed: {compressed.Length} bytes, compression ratio: {ratio:F2}x");
                LogBox.AppendText("=======\n");
            }
            catch (Exception ex)
            {
                Log($"Compression failed: {ex.Message}");
            }
        }

        //"Decompress" button pressing handler
        private void Decompress_Click(object sender, RoutedEventArgs e)
        {
            //opening file dialog for the custom extention files
            opener.OpenCompressedFile();
            try
            {
                Log($"Decompressing: {opener.FileName}");
                byte[] data = File.ReadAllBytes(opener.FilePath); //reading the content of compressed file

                var sw = Stopwatch.StartNew(); //starting timer
                var (pixels, w, h) = compressor.Decompress(data);
                sw.Stop(); //stopping timer after decompression

                //forming BMP-image based on the restored content
                var wb = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr24, null);
                wb.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 3, 0);
                DecompressedImage.Source = wb;

                //output of the decompression process characteristics
                Log($"Decompression time: {sw.ElapsedMilliseconds} ms");
                Log($"Decompressed: {pixels.Length} bytes ({w}×{h})");
            }
            catch (Exception ex)
            {
                Log($"Decompression failed: {ex.Message}");
            }
        }
    }
}
