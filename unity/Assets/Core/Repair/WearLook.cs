using System;
using System.Collections.Generic;

namespace Forklift.Core
{
    /// How a removed part looks in the hand. Bad condition picks a wear kind. Port of wear_look.gd.
    /// The texture is a 64×64 RGB buffer so M3b can upload it. No engine types.
    public static class WearLook
    {
        public const int FaultBelow = 70;
        public const int TextureSize = 64;

        static readonly Dictionary<string, Image> Textures = new Dictionary<string, Image>();

        public static WearReport Describe(PartState state)
        {
            if (state == null)
                return Describe("", 100, false, false);
            return Describe(state.Name, state.Condition, state.Gasket, state.Cleanable);
        }

        public static WearReport Describe(string name, int condition, bool gasket, bool cleanable)
        {
            bool fault = condition < FaultBelow;
            string lower = (name ?? "").ToLowerInvariant();
            string kind = "sound";
            string label = "Looks serviceable";
            Float3 color = new Float3(0.55f, 0.58f, 0.6f);
            if (fault)
            {
                if (lower.Contains("contactor") || lower.Contains("connector") || lower.Contains("contact"))
                {
                    kind = "burnt_contact";
                    label = "Burnt contact";
                    color = new Float3(0.16f, 0.12f, 0.1f);
                }
                else if (lower.Contains("hose"))
                {
                    kind = "cracked_hose";
                    label = "Cracked hose";
                    color = new Float3(0.14f, 0.13f, 0.12f);
                }
                else if (gasket || lower.Contains("seal") || lower.Contains("cylinder"))
                {
                    kind = "scored_seal";
                    label = "Scored seal";
                    color = new Float3(0.45f, 0.32f, 0.18f);
                }
                else if (cleanable)
                {
                    kind = "dirty";
                    label = "Dirt packed in";
                    color = new Float3(0.35f, 0.32f, 0.22f);
                }
                else
                {
                    kind = "worn";
                    label = "Worn";
                    color = new Float3(0.4f, 0.28f, 0.2f);
                }
            }
            return new WearReport
            {
                Kind = kind,
                Label = label,
                Fault = fault,
                Color = color,
                Condition = condition,
            };
        }

        public static Image Paint(string kind)
        {
            string key = kind ?? "";
            Image cached;
            if (Textures.TryGetValue(key, out cached))
                return cached;
            Image image = Draw(key);
            Textures[key] = image;
            return image;
        }

        static Image Draw(string kind)
        {
            double br = 0.55, bg = 0.57, bb = 0.6;
            double mr = 0.25, mg = 0.25, mb = 0.27;
            if (kind == "cracked_hose")
            {
                br = 0.11; bg = 0.11; bb = 0.12;
                mr = 0.68; mg = 0.62; mb = 0.52;
            }
            else if (kind == "burnt_contact")
            {
                br = 0.08; bg = 0.07; bb = 0.06;
                mr = 0.78; mg = 0.34; mb = 0.08;
            }
            else if (kind == "scored_seal")
            {
                br = 0.5; bg = 0.36; bb = 0.22;
                mr = 0.14; mg = 0.09; mb = 0.06;
            }
            else if (kind == "dirty")
            {
                br = 0.34; bg = 0.31; bb = 0.2;
                mr = 0.14; mg = 0.12; mb = 0.08;
            }
            else if (kind == "worn")
            {
                br = 0.42; bg = 0.34; bb = 0.28;
                mr = 0.2; mg = 0.15; mb = 0.11;
            }
            var image = new Image();
            byte r = Channel(br);
            byte g = Channel(bg);
            byte b = Channel(bb);
            for (int i = 0; i < image.Rgb.Length; i += 3)
            {
                image.Rgb[i] = r;
                image.Rgb[i + 1] = g;
                image.Rgb[i + 2] = b;
            }
            byte markR = Channel(mr);
            byte markG = Channel(mg);
            byte markB = Channel(mb);
            for (int x = 0; x < TextureSize; x++)
            {
                if (kind == "cracked_hose")
                {
                    int y = 18 + (int)(Math.Sin(x * 0.35) * 5.0);
                    image.Set(x, y, markR, markG, markB);
                    image.Set(x, y + 1, markR, markG, markB);
                    int y2 = 44 + (int)(Math.Sin(x * 0.5 + 1.2) * 4.0);
                    image.Set(x, y2, markR, markG, markB);
                }
                else if (kind == "burnt_contact")
                {
                    if (x % 5 == 0)
                    {
                        int y = 8 + (x * 3) % 48;
                        image.Set(x, y, markR, markG, markB);
                        image.Set(Math.Min(x + 1, 63), y, markR, markG, markB);
                        image.Set(x, Math.Min(y + 1, 63), Channel(0.4), Channel(0.16), Channel(0.05));
                    }
                }
                else if (x % 4 == 0)
                {
                    for (int y = 8; y < 56; y++)
                    {
                        if (y % 9 < 2)
                            image.Set(x, y, markR, markG, markB);
                    }
                }
            }
            return image;
        }

        static byte Channel(double value)
        {
            int scaled = (int)Math.Round(value * 255.0, MidpointRounding.AwayFromZero);
            if (scaled < 0)
                return 0;
            if (scaled > 255)
                return 255;
            return (byte)scaled;
        }

        public sealed class Image
        {
            public byte[] Rgb = new byte[TextureSize * TextureSize * 3];

            public void Set(int x, int y, byte r, byte g, byte b)
            {
                if (x < 0 || y < 0 || x >= TextureSize || y >= TextureSize)
                    return;
                int index = (y * TextureSize + x) * 3;
                Rgb[index] = r;
                Rgb[index + 1] = g;
                Rgb[index + 2] = b;
            }

            public bool SameRgb(int x0, int y0, int x1, int y1)
            {
                int a = (y0 * TextureSize + x0) * 3;
                int b = (y1 * TextureSize + x1) * 3;
                return Rgb[a] == Rgb[b] && Rgb[a + 1] == Rgb[b + 1] && Rgb[a + 2] == Rgb[b + 2];
            }
        }
    }
}
