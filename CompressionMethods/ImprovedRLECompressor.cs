using System;
using System.IO;

public class ImprovedRleCompressor : IImageCompressor
{
    private readonly byte[] Magic = { (byte)'I', (byte)'R', (byte)'L', (byte)'E' };

    public byte[] Compress(byte[] rgb24Bytes, int width, int height)
    {
        if (rgb24Bytes == null) throw new ArgumentNullException(nameof(rgb24Bytes));
        if (rgb24Bytes.Length != width * height * 3) throw new ArgumentException("Pixels length mismatch");

        using (var ms = new MemoryStream())
        using (var bw = new BinaryWriter(ms))
        {
            /*Header is written to the custom format *.IRLE-file.
             It is not header for identifying sequence type by RLE algorithm, it is custom header.*/
            bw.Write(Magic);
            bw.Write(width);
            bw.Write(height);
            bw.Write((byte)24);

            int totalPixels = width * height;
            int idx = 0;
            Span<byte> pix = rgb24Bytes;

            //cycle to the end of pixel array
            while (idx < totalPixels)
            {
                int runLen = 1;
                /*Incrementing the counter of the run of pixels
                with all the same appropriate bytes,
                until the end of pixel array or filling the 7-bit counter.*/
                while (idx + runLen < totalPixels && runLen < 127)
                {
                    //checking if the appropriate bytes of the neighboring pixels are the same
                    int a = (idx) * 3;
                    int b = (idx + runLen) * 3;
                    if (pix[a] != pix[b] || pix[a + 1] != pix[b + 1] || pix[a + 2] != pix[b + 2])
                        break;
                    runLen++;
                }

                //If the run of the pixels with the same values was found:
                if (runLen >= 2)
                {
                    /*checking if the run of pixels with identical values has ended
                     or its counter is filled*/
                    int fullRun = runLen;
                    while (idx + fullRun < totalPixels)
                    {
                        int a = (idx) * 3;
                        int b = (idx + fullRun) * 3;
                        if (pix[a] != pix[b] || pix[a + 1] != pix[b + 1] || pix[a + 2] != pix[b + 2])
                            break;
                        fullRun++;
                    }

                    /*compressing the run as <header bit + counter, 3 bytes of pixel>
                    and writting it to the compressed file*/
                    int toWrite = fullRun;
                    while (toWrite > 0)
                    {
                        int chunk = Math.Min(127, toWrite);
                        byte header = (byte)(0x80 | (byte)chunk); /*0x80 equals to 128 in HEX,
                        1 is set in MSB and other 7 bits represent the counter*/
                        bw.Write(header);
                        //writing repeating pixel bytes to the compressed file
                        int a = idx * 3;
                        bw.Write(rgb24Bytes[a]);
                        bw.Write(rgb24Bytes[a + 1]);
                        bw.Write(rgb24Bytes[a + 2]);
                        toWrite -= chunk;
                        idx += chunk;
                    }
                }
                //if there is no run of the pixels with the same values:
                else
                {
                    int seqStart = idx;
                    int seqCount = 0;
                    /*checking if the pixels values are different
                    untill the end of the pixel array or filling the counter*/
                    while (idx + seqCount < totalPixels && seqCount < 127)
                    {
                        bool nextEqual = false;
                        if (idx + seqCount + 1 < totalPixels)
                        {
                            int a = (idx + seqCount) * 3;
                            int b = (idx + seqCount + 1) * 3;
                            nextEqual = (pix[a] == pix[b] && pix[a + 1] == pix[b + 1] && pix[a + 2] == pix[b + 2]);
                        }
                        if (nextEqual) break;
                        seqCount++;
                    }

                    /*compressing the run of pixels with the different appropriate bytes values
                    and writing to the file*/
                    byte header = (byte)(seqCount & 0x7F); //0 is set in MSB, there is a counter in other 7 bits
                    bw.Write(header); //header is written to the file
                    for (int k = 0; k < seqCount; k++)
                    {
                        int a = (seqStart + k) * 3;
                        bw.Write(rgb24Bytes[a]);
                        bw.Write(rgb24Bytes[a + 1]);
                        bw.Write(rgb24Bytes[a + 2]);
                    }
                    idx += seqCount;
                }
            }

            bw.Flush();
            return ms.ToArray();
        }
    }

    public (byte[] Pixels, int Width, int Height) Decompress(byte[] fileBytes)
    {
        if (fileBytes == null) throw new ArgumentNullException(nameof(fileBytes));
        using (var ms = new MemoryStream(fileBytes))
        using (var br = new BinaryReader(ms))
        {
            var magic = br.ReadBytes(4);
            if (magic.Length != 4 || magic[0] != 'I' || magic[1] != 'R' || magic[2] != 'L' || magic[3] != 'E')
                throw new InvalidDataException("Not an IRLE file");

            //custom *.IRLE-file header is read
            int width = br.ReadInt32();
            int height = br.ReadInt32();
            byte bpp = br.ReadByte();
            if (bpp != 24) throw new NotSupportedException("Only 24bpp supported");

            int totalPixels = width * height;
            var outPixels = new byte[totalPixels * 3];
            int written = 0;

            //cycle through all pixel in the compressed file
            while (written < totalPixels && ms.Position < ms.Length)
            {
                byte header = br.ReadByte(); //reading custom file header
                bool isRun = (header & 0x80) != 0; //Is it the sequence of pixels with all the same appropriate bytes?
                int count = header & 0x7F; //retrieving the counter 
                if (count == 0) throw new InvalidDataException("Zero count not allowed");

                /*If it is the sequence of pixels with all the same appropriate bytes,
                the bytes are read ones per sequence.*/
                if (isRun)
                {
                    //Restoring bytes to the output file.
                    byte b = br.ReadByte();
                    byte g = br.ReadByte();
                    byte r = br.ReadByte();

                    for (int k = 0; k < count; k++)
                    {
                        int pos = (written + k) * 3;
                        outPixels[pos] = b;
                        outPixels[pos + 1] = g;
                        outPixels[pos + 2] = r;
                    }
                    written += count;
                }
                /*If the sequence consists of pixels with different byte triples,
                    the bytes are read for every pixel.*/
                else
                {
                    //Restoring bytes to the output file.
                    for (int k = 0; k < count; k++)
                    {
                        byte b = br.ReadByte();
                        byte g = br.ReadByte();
                        byte r = br.ReadByte();
                        int pos = (written + k) * 3;
                        outPixels[pos] = b;
                        outPixels[pos + 1] = g;
                        outPixels[pos + 2] = r;
                    }
                    written += count;
                }
            }

            return (outPixels, width, height);
        }
    }
}
