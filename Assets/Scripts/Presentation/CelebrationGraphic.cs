using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace LuckyTrio
{
    /// <summary>
    /// Draws an entire bank of lights, moving beams, sparks and foil in a single
    /// UI mesh. All trajectories sample elapsed time so WebGL can skip a frame.
    /// </summary>
    public sealed class CelebrationGraphic : MaskableGraphic
    {
        private enum Shape { Solid, Glow, Bulb, Beam, Ring, Star, Shade }

        private static readonly Color Gold = new Color(1, 0.68f, 0.07f);
        private static readonly Color Ice = new Color(0.05f, 0.98f, 1);
        private static readonly Color Ruby = new Color(1, 0.06f, 0.24f);
        private static readonly Color Violet = new Color(0.87f, 0.24f, 1);
        private static readonly Color Cream = new Color(1, 0.96f, 0.64f);
        private static readonly Color[] Foil = { Gold, Ice, Ruby, Cream, Gold, Violet };

        private bool classic;
        private float time;
        private float envelope;
        private VertexHelper mesh;
        private Vector2[] arch;

        public void Configure(bool classicSkin, Image[] bulbs)
        {
            classic = classicSkin;
            arch = new Vector2[bulbs.Length];
            for (int i = 0; i < bulbs.Length; i++)
            {
                Vector2 p = bulbs[i].rectTransform.anchoredPosition;
                arch[i] = new Vector2(p.x, -p.y);
            }
        }

        public void RenderAt(float seconds)
        {
            time = seconds;
            envelope = Clamp01(seconds * 10) * Clamp01((CabinetLights.ShowDuration - seconds) * 3);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (arch == null || envelope <= 0) return;
            mesh = vertices;
            StageLighting();
            ReelAccents();
            ChaseLights();
            Fireworks();
            FoilShower();
            mesh = null;
        }

        private static float Wave(float phase) => 0.5f + 0.5f * Cos(phase);
        private static float Random01(int seed) => Repeat(Sin(seed * 32.17f + 2.6f) * 721.367f, 1);
        private static Vector2 Direction(float angle) => new Vector2(Cos(angle), Sin(angle));

        private void StageLighting()
        {
            // Silhouette the upper sign and outer sides while the payline stays lit.
            Color shade = new Color(0.035f, 0.008f, 0.09f);
            float height = classic ? 370 : 303;
            Quad(new Vector2(836, 0), 1672, height * 2, shade, 0.83f, Shape.Shade);
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = 836 + side * 836;
                Quad(new Vector2(edge, 412), 810, 1030, shade, classic ? 0.34f : 0.75f, Shape.Glow);
                Vector2 source = new Vector2(836 + side * (classic ? 440 : 654), 740);
                for (int j = 0; j < 3; j++)
                {
                    float sweep = 0.5f + 0.5f * Sin(3.1f * time + j * 0.7f);
                    Vector2 end = new Vector2(836 + side * (760 - 820 * sweep - 140 * j), -160);
                    Beam(source, end, 11, 195, j == 1 ? Ice : Gold, 0.44f);
                }
                Quad(source, 210, 210, Gold, 0.83f, Shape.Glow);
            }

            var origin = new Vector2(836, 152);
            for (int i = 0; i < 32; i++)
            {
                float angle = i * PI / 16 + time * 0.42f;
                float length = 330 + 370 * Pow(Abs(Cos(angle)), 5);
                Beam(origin, origin + length * Direction(angle), 7, length * 0.17f,
                    i % 3 == 0 ? Ice : Gold, 0.66f);
            }
            Quad(origin, 1360, 418, Gold, 0.92f, Shape.Glow);
            float finish = Clamp01((time - 4.68f) / 0.85f);
            if (finish > 0)
                Quad(origin, 1850 * finish, 740 * finish, Cream, 1 - finish, Shape.Ring);
        }

        private void ReelAccents()
        {
            float spacing = classic ? 187.2f : 373;
            float radius = classic ? 81 : 163;
            for (int i = 0; i < 3; i++)
            {
                var center = new Vector2(836 + (i - 1) * spacing, classic ? 527 : 436);
                float age = time - 0.12f - i * 0.35f;
                if (age < 0) continue;
                float hit = Clamp01(age / 0.58f);
                float ring = radius * (1.6f + 1.3f * hit);
                Quad(center, ring, ring, Gold, 1 - hit, Shape.Ring);
                for (int j = 0; j < 8; j++)
                {
                    float a = j * PI * 0.25f + time * 1.9f + i;
                    float size = (classic ? 38 : 76) * (0.25f + Wave(a * 3 + time * 2));
                    var pos = center + Direction(a) * radius * 0.88f;
                    Quad(pos, size, size, Cream, 0.97f, Shape.Star, time + i);
                }
                // A pair of moving dashes meet at each corner of the reel.
                for (int k = 0; k < 4; k++)
                {
                    var axis = Direction(k * PI * 0.5f);
                    var cross = new Vector2(-axis.y, axis.x);
                    Vector2 start = center - axis * radius - cross * radius;
                    Vector2 end = start + axis * (radius * 2);
                    Beam(start, end, 5, 5, Gold, 0.84f);
                    Vector2 dash = Vector2.Lerp(start, end, Repeat(age * 1.5f, 1));
                    Beam(dash, dash - axis * (radius * 0.54f), 11, 4, Cream, 0.98f);
                    Quad(dash, 55, 55, Gold, 0.9f, Shape.Bulb);
                }
            }
        }

        private void ChaseLights()
        {
            for (int i = 0; i < arch.Length; i++)
            {
                float p = i / (arch.Length - 1f);
                Lamp(arch[i], p, i, classic ? 55 : 94);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 836 + side * (classic ? 410 : 610);
                for (int i = 0; i <= 24; i++)
                {
                    float u = i / 24f;
                    float curve = classic ? 0 : Sin(PI * u) * 34;
                    Lamp(new Vector2(x + side * curve, 766 - 537 * u), u, i, 58);
                }
                // The payline and credit readout get their own travelling rows.
                int count = classic ? 18 : 31;
                for (int i = 0; i <= count; i++)
                {
                    float u = i / (float)count;
                    float y = classic ? 365 : 249;
                    float xPos = 836 + side * (i + 0.5f) * (classic ? 15.7f : 16.9f);
                    Lamp(new Vector2(xPos, y), u, i, 40);
                    Lamp(new Vector2(xPos, classic ? 686 : 618), u, i, 40);
                }
            }
        }

        private void Lamp(Vector2 pos, float u, int index, float size)
        {
            float energy;
            Color tint;
            if (time < 1.25f) // Build from the centre in three fanfare pulses.
            {
                energy = Pow(Wave(18 * time - Abs(u - 0.5f) * 11), 2);
                tint = Color.Lerp(Ruby, Gold, energy);
            }
            else if (time < 2.70f) // Mirrored colour chases climb both sides.
            {
                float phase = u * 14 - time * 14;
                energy = Wave(phase);
                tint = Color.Lerp(Ice, Violet, Wave(phase * 0.5f));
            }
            else if (time < 4.68f) // Counter-motion and alternating banks.
            {
                float direction = (index / 5) % 2 == 0 ? 1 : -1;
                energy = Wave(12 * time + direction * 19 * u);
                tint = Color.Lerp(Ruby, Gold, Wave(time * 6 + index * 0.67f));
            }
            else // All gold on the landing chord.
            {
                energy = 0.75f + 0.25f * Wave((time - 4.68f) * 12 - 5 * u);
                tint = Color.Lerp(Gold, Cream, Wave(14 * u - time * 11));
            }
            float diameter = size * (0.72f + 0.46f * energy);
            Quad(pos, diameter, diameter, tint, 0.50f + 0.50f * energy, Shape.Bulb);
            if (energy > 0.54f)
                Quad(pos, size * 2.2f, size * 2.2f, tint, (energy - 0.54f) * 0.94f, Shape.Glow);
        }

        private void Fireworks()
        {
            for (int burst = 0; burst < 14; burst++)
            {
                float age = time - (burst / 2) * 0.75f - (burst % 2) * 0.15f;
                if (age < 0 || age > 1.04f) continue;
                float x = 100 + 198 * Random01(16 + burst);
                float y = 158 + 440 * Random01(147 + burst);
                // Keep the bright centre of the burst off Classic's balance panel.
                if (classic && burst % 2 == 0) y = burst % 4 == 0 ? 735 : 142;
                Vector2 center = new Vector2(burst % 2 == 0 ? x : 1672 - x, y);
                Color tint = Foil[(burst * 5) % Foil.Length];
                Quad(center, 354, 354, tint, 0.78f * Clamp01(1 - age * 2.5f), Shape.Glow);
                for (int i = 0; i < 29; i++)
                {
                    Vector2 v = Direction(i * 2.4f + burst) * (127 + 267 * Random01(i + burst));
                    Vector2 head = center + v * (1 - Exp(-age * 3)) + Vector2.up * (155 * age * age);
                    Vector2 tail = head - v * (0.32f * Exp(-age * 2.8f)) - Vector2.up * (22 * age);
                    Color color = i % 3 == 0 ? Cream : tint;
                    Beam(head, tail, 8, 1, color, 1 - age);
                    Quad(head, 32, 32, color, 1 - age, Shape.Bulb);
                }
            }
        }

        private void FoilShower()
        {
            for (int i = 0; i < 176; i++)
            {
                float age = time - 1.19f - 2.9f * Random01(i);
                if (age < 0 || age > 2.5f) continue;
                float angle = age * (3 + i % 9) + i;
                float x = Random01(i + 321) * 1672 + 58 * Sin(angle * 0.63f);
                float y = -35 + 242 * age + age * age * (90 + 165 * Random01(701 + i));
                if (y > 935) continue;
                // Leave the LED counter and credits legible throughout the shower.
                if (y > 616 && x > 380 && x < 1290) continue;
                float size = 9 + 15 * Random01(i + 251);
                Quad(new Vector2(x, y), size, 2 + size * 0.54f * Abs(Cos(angle)),
                    Foil[i % Foil.Length], 0.96f, Shape.Solid, angle);
            }
        }

        private void Beam(Vector2 from, Vector2 to, float startWidth, float endWidth, Color tint, float intensity)
        {
            Vector2 v = (to - from).normalized;
            Vector2 normal = new Vector2(-v.y, v.x) * 0.5f;
            Add(from - normal * startWidth, from + normal * startWidth,
                to + normal * endWidth, to - normal * endWidth, tint, intensity, Shape.Beam);
        }

        private void Quad(Vector2 center, float w, float h, Color tint, float intensity,
            Shape shape = Shape.Solid, float angle = 0)
        {
            Vector2 axis = angle == 0 ? Vector2.right : Direction(angle);
            Vector2 dx = axis * (w * 0.5f);
            Vector2 dy = new Vector2(-axis.y, axis.x) * (h * 0.5f);
            Add(center - dx - dy, center + dx - dy, center + dx + dy, center - dx + dy,
                tint, intensity, shape);
        }

        private void Add(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint, float opacity, Shape shape)
        {
            if (opacity <= 0) return;
            tint.a = Clamp01(opacity * envelope);
            int first = mesh.currentVertCount;
            Vertex(a, -1, 1, tint, shape);
            Vertex(b, 1, 1, tint, shape);
            Vertex(c, 1, -1, tint, shape);
            Vertex(d, -1, -1, tint, shape);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void Vertex(Vector2 point, float u, float v, Color32 tint, Shape shape)
        {
            // Cabinet coordinates run down from the top left of a 1672 x 941 panel.
            var vertex = UIVertex.simpleVert;
            vertex.position = new Vector3(point.x - 836, 470.5f - point.y);
            vertex.color = tint;
            vertex.uv0 = new Vector2(u, v);
            vertex.uv1 = new Vector2((float)shape, 0);
            mesh.AddVert(vertex);
        }
    }
}
