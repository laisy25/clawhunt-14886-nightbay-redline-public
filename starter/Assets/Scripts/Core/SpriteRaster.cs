using System;

namespace NightbayRedline.Core
{
    /// <summary>Generates top-down car textures (front of the car is the top row of the image).</summary>
    public static class SpriteRaster
    {
        public static Rgba[] RenderCar(int width, int height, byte bodyR, byte bodyG, byte bodyB)
        {
            Rgba[] buf = new Rgba[width * height];
            Rgba body = new Rgba(bodyR, bodyG, bodyB, 255);
            Rgba stripe = new Rgba(240, 240, 236, 255);
            Rgba tyre = new Rgba(16, 16, 18, 255);
            Rgba glass = new Rgba(28, 48, 74, 255);
            Rgba lamp = new Rgba(255, 236, 150, 255);

            for (int y = 0; y < height; y++)
            {
                float ny = ((y + 0.5f) / height) * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f;
                    float ax = nx < 0f ? -nx : nx;
                    Rgba c = Rgba.Transparent;

                    // Four tyres just outside the body.
                    if (ax > 0.38f && ax < 0.62f)
                    {
                        if ((ny > 0.10f && ny < 0.38f) || (ny > -0.42f && ny < -0.14f))
                        {
                            c = tyre;
                        }
                    }

                    // Rounded body: narrower at the nose and tail.
                    float bodyHalf = 0.38f;
                    if (ny > 0.40f) bodyHalf -= (ny - 0.40f) * 0.55f;
                    if (ny < -0.40f) bodyHalf -= (-ny - 0.40f) * 0.55f;
                    if (ax <= bodyHalf && ny > -0.50f && ny < 0.50f)
                    {
                        c = body;
                        // Windscreen and rear glass.
                        if (ax < 0.24f && ny > 0.10f && ny < 0.28f) c = glass;
                        if (ax < 0.21f && ny > -0.34f && ny < -0.20f) c = glass;
                        // Twin centre stripes.
                        if (ax < 0.05f) c = stripe;
                        // Headlights.
                        if (ny > 0.38f && ax > 0.16f && ax < 0.28f) c = lamp;
                    }

                    buf[y * width + x] = c;
                }
            }
            return buf;
        }
    }
}
