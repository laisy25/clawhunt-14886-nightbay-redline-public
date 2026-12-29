using System;
using System.IO;
using NightbayRedline.Core;

/// <summary>
/// Development-only preview: writes MapRaster output as a binary PPM.
/// The real game rasterizes the same MapRaster at 2048x1536 at startup.
/// This preview is 1024x768 (the full 4:3 world) for documentation and is not a runtime asset.
/// </summary>
public static class RenderPreview
{
    public static int Main(string[] args)
    {
        int width = args.Length > 1 ? int.Parse(args[1]) : 1024;
        int height = args.Length > 2 ? int.Parse(args[2]) : 768;
        string path = args.Length > 0 ? args[0] : "track-map.ppm";
        Track track = new Track();
        Rgba[] buf = MapRaster.Render(track, width, height);
        using (FileStream fs = File.Create(path))
        {
            byte[] header = System.Text.Encoding.ASCII.GetBytes("P6\n" + width + " " + height + "\n255\n");
            fs.Write(header, 0, header.Length);
            byte[] row = new byte[width * 3];
            for (int y = height - 1; y >= 0; y--)
            {
                for (int x = 0; x < width; x++)
                {
                    Rgba c = buf[y * width + x];
                    row[x * 3] = c.R;
                    row[x * 3 + 1] = c.G;
                    row[x * 3 + 2] = c.B;
                }
                fs.Write(row, 0, row.Length);
            }
        }
        Console.WriteLine("wrote " + path + " " + width + "x" + height);
        return 0;
    }
}
