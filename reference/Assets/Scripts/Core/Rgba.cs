namespace NightbayRedline.Core
{
    /// <summary>Engine-independent RGBA8 pixel (row 0 is the bottom row of a texture).</summary>
    public struct Rgba
    {
        public byte R;
        public byte G;
        public byte B;
        public byte A;

        public Rgba(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public static Rgba Transparent { get { return new Rgba(0, 0, 0, 0); } }
    }
}
