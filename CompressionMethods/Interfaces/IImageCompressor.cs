//common interface for all compression methods
public interface IImageCompressor
{
    byte[] Compress(byte[] rgb24Pixels, int width, int height);
    (byte[] Pixels, int Width, int Height) Decompress(byte[] fileBytes);
}