using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Original normalized foliage geometry shared by all instances of a species.</summary>
    internal static class VegetationArt
    {
        /// <summary>Build a single-submesh mesh within the catalog envelope, independent of world generation.</summary>
        internal static Mesh Create(int kind, bool distant = false)
        {
            if (kind < 0 || kind >= WorldArtCatalog.PlantSlots) throw new ArgumentOutOfRangeException(nameof(kind));
            var b = new Builder();
            switch (kind)
            {
                case 0: // Broad oak crown with asymmetric overlapping lobes.
                    b.Lobe(0, .48f, 0, .38f, .43f, .36f, distant ? 5 : 8, 11);
                    if (!distant)
                    {
                        b.Lobe(-.22f, .37f, .07f, .25f, .29f, .25f, 7, 23);
                        b.Lobe(.23f, .46f, .08f, .26f, .32f, .25f, 7, 31);
                        b.Lobe(.02f, .68f, -.16f, .28f, .29f, .27f, 7, 47);
                        b.Lobe(-.05f, .34f, -.23f, .28f, .28f, .25f, 7, 53);
                    }
                    break;
                case 1: // Overlapping tapered conifer tiers.
                    if (distant)
                    {
                        b.Radial(Vector3.zero, 5, new[] { .49f, .33f, .02f }, new[] { 0f, .32f, .69f }, 1f, 61);
                        b.Radial(Vector3.zero, 5, new[] { .31f, .19f, .02f }, new[] { .43f, .66f, 1f }, 1f, 73);
                    }
                    else
                    {
                        b.Cone(0, .58f, .49f, 9, 61);
                        b.Cone(.32f, .82f, .37f, 8, 67);
                        b.Cone(.57f, 1f, .25f, 7, 71);
                    }
                    break;
                case 2: // Willow canopy with long hanging side lobes.
                    if (distant)
                    {
                        b.Radial(Vector3.zero, 6, new[] { .40f, .48f, .43f, .05f },
                            new[] { .04f, .28f, .65f, .98f }, 1f, 79);
                        break;
                    }
                    b.Lobe(0, .64f, 0, .38f, .34f, .38f, 8, 79);
                    const int curtains = 6;
                    for (int i = 0; i < curtains; i++)
                    {
                        float a = i * Mathf.PI * 2 / curtains;
                        b.Lobe(Mathf.Cos(a)*.29f, .43f, Mathf.Sin(a)*.29f,
                            .20f, .41f, .20f, 5, 83+i);
                    }
                    break;
                case 3:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * Mathf.PI * 2 / 5;
                        b.Lobe(Mathf.Cos(a)*.20f, .36f + .07f*(i%2), Mathf.Sin(a)*.20f,
                            .28f, .34f, .28f, 6, 101+i);
                    }
                    break;
                case 4:
                    for (int i = 0; i < 9; i++) b.Blade(i);
                    break;
                case 5: // Bark taper with visible root flare.
                    b.Radial(Vector3.zero, 8, new[] { .49f, .25f, .21f, .16f },
                        new[] { 0f, .14f, .56f, 1f }, 1f, 109);
                    break;
                case 6:
                    b.Radial(new Vector3(-.16f,0,.08f), 5, new[] { .30f, .37f, .04f },
                        new[] { 0f, .43f, .96f }, 1f, 127);
                    b.Radial(new Vector3(.18f,0,-.10f), 5, new[] { .29f, .35f, .04f },
                        new[] { 0f, .45f, .82f }, 1f, 137);
                    break;
            }
            return b.Finish("AOC foliage " + kind + (distant ? " far" : " near"));
        }

        /// <summary>Apply a shared detail texture only to built-in art, preserving imported mesh overrides.</summary>
        internal static void Configure(Material material, bool builtIn, bool bark)
        {
            if (material == null || !material.HasProperty("_PlantArt")) return;
            Texture2D texture = builtIn ? Resources.Load<Texture2D>(bark ? "AocVegetation/Bark" : "AocVegetation/Leaves") : null;
            material.SetFloat("_PlantArt", texture != null ? 1f : 0f);
            if (texture != null) material.SetTexture("_PlantTexture", texture);
        }

        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<int> triangles = new List<int>();
            private readonly List<Vector2Int> seams = new List<Vector2Int>();

            /// <summary>Deterministic local variation without touching Unity's random state.</summary>
            private static float Noise(int n)
            {
                unchecked
                {
                    uint x = (uint)n * 747796405u + 2891336453u;
                    x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u;
                    return ((x >> 22) ^ x) % 1024 / 1023f;
                }
            }

            /// <summary>Add a textured vertex with restrained value variation.</summary>
            private void Add(Vector3 position, Vector2 texcoord, float shade)
            {
                vertices.Add(position); uv.Add(texcoord);
                colors.Add(new Color(shade, shade, shade, 1));
            }

            /// <summary>Add an outward-facing triangle.</summary>
            private void Tri(int a, int b, int c)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
            }

            /// <summary>Build a rounded irregular crown lobe with capped radial rings.</summary>
            internal void Lobe(float x, float y, float z, float rx, float ry, float rz, int sides, int seed)
            {
                Radial(new Vector3(x, y, z), sides,
                    new[] { rx*.25f, rx*.87f, rx, rx*.65f, rx*.11f },
                    new[] { -ry, -ry*.52f, 0f, ry*.65f, ry }, rz/rx, seed);
            }

            /// <summary>Create one textured conifer tier, narrowing towards its top.</summary>
            internal void Cone(float bottom, float top, float radius, int sides, int seed)
            {
                Radial(Vector3.zero, sides, new[] { radius*.84f, radius, radius*.45f, radius*.04f },
                    new[] { bottom, bottom+(top-bottom)*.13f, bottom+(top-bottom)*.57f, top }, 1f, seed);
            }

            /// <summary>Create a closed radial surface; duplicate the texture seam, keeping its positions identical.</summary>
            internal void Radial(Vector3 center, int sides, float[] radius, float[] height, float aspect, int seed)
            {
                int first = vertices.Count, stride = sides + 1;
                for (int r = 0; r < radius.Length; r++)
                for (int s = 0; s <= sides; s++)
                {
                    int segment = s % sides;
                    float a = segment * Mathf.PI * 2 / sides;
                    float variation = .91f + .09f * Noise(seed + r*37 + segment*17);
                    float rr = radius[r] * variation;
                    Vector3 pos = center + new Vector3(Mathf.Cos(a)*rr, height[r], Mathf.Sin(a)*rr*aspect);
                    Add(pos, new Vector2((float)s/sides, (float)r/(radius.Length-1)), .72f + .28f*Noise(seed+segment*19+r*43));
                }
                for (int r = 0; r < radius.Length; r++)
                    seams.Add(new Vector2Int(first+r*stride, first+r*stride+sides));
                for (int r = 0; r < radius.Length-1; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = first+r*stride+s, b = a+1, c = a+stride, d = c+1;
                    Tri(a,c,b); Tri(b,c,d);
                }
                int bottom = vertices.Count;
                Add(center+Vector3.up*height[0], new Vector2(.5f,0), .72f);
                int top = vertices.Count;
                Add(center+Vector3.up*height[height.Length-1], new Vector2(.5f,1), 1f);
                int last = first+(radius.Length-1)*stride;
                for (int s = 0; s < sides; s++)
                {
                    Tri(bottom,first+s,first+s+1); Tri(top,last+s+1,last+s);
                }
            }

            /// <summary>Create a curved, double-sided grass blade without relying on shader culling settings.</summary>
            internal void Blade(int seed)
            {
                float a = seed * 2.399963f;
                Vector3 radial = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 side = new Vector3(-radial.z,0,radial.x)*.055f;
                Vector3 root = radial*(.05f+.10f*Noise(seed+211));
                Vector3 middle = root+radial*.12f+Vector3.up*.39f;
                Vector3 tip = root+radial*.32f+Vector3.up*(.68f+.31f*Noise(seed+223));
                int i = vertices.Count;
                Add(root-side, Vector2.zero,.66f); Add(root+side,Vector2.right,.72f);
                Add(middle-side*.65f,new Vector2(0,.5f),.88f); Add(middle+side*.65f,new Vector2(1,.5f),.92f);
                Add(tip,new Vector2(.5f,1),1f);
                // Duplicate reversed faces so recalculated normals do not cancel.
                Tri(i,i+2,i+1); Tri(i+1,i+2,i+3); Tri(i+2,i+4,i+3);
                for (int j=0;j<5;j++) Add(vertices[i+j],uv[i+j],colors[i+j].r);
                Tri(i+5,i+6,i+7); Tri(i+6,i+8,i+7); Tri(i+7,i+8,i+9);
            }

            /// <summary>Finalize a single reusable mesh with UVs, colors and normals.</summary>
            internal Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals();
                Vector3[] normals = mesh.normals;
                foreach (Vector2Int seam in seams)
                    normals[seam.x] = normals[seam.y] = (normals[seam.x]+normals[seam.y]).normalized;
                mesh.normals = normals; mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
