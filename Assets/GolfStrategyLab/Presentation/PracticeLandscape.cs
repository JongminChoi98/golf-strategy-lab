using System.Collections.Generic;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    /// <summary>Practice perimeter and grass details. One mesh, two materials, no colliders.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class PracticeLandscape : MonoBehaviour
    {
        [SerializeField]
        private ShortGameSceneContext context;
        private Mesh scenery;
        private void OnEnable()
        {
            if (!context)
                return;
            var terrain = ShortGameSceneContext.RequireTerrain(context, this);
            var bounds = terrain.Bounds;
            var centre = new Vector3((float)(bounds.MinX + bounds.MaxX) / 2, (float)terrain.GroundHeight, (float)(bounds.MinZ + bounds.MaxZ) / 2);
            float halfX = (float)(bounds.MaxX - bounds.MinX) / 2, halfZ = (float)(bounds.MaxZ - bounds.MinZ) / 2;
            var vertices = new List<Vector3>();
            var colours = new List<Color32>();
            var uvs = new List<Vector2>();
            var solid = new List<int>();
            var leaves = new List<int>();
            var random = new System.Random(517);
            const int slices = 240;
            float step = 2 * Mathf.PI / slices;
            var angles = new float[slices + 1];
            for (int i = 0; i <= slices; i++)
                angles[i] = i * step;
            float cornerAngle = Mathf.Atan2(halfX, halfZ);
            foreach (float corner in new[] { cornerAngle, Mathf.PI - cornerAngle, Mathf.PI + cornerAngle, 2 * Mathf.PI - cornerAngle })
                angles[Mathf.RoundToInt(corner / step)] = corner;
            // Concentric rectangular apron and increasingly distant foothills. Inner edge is exactly the field edge.
            float[] distance =
            {
                0,
                .5f,
                3,
                10,
                22,
                38,
                55,
                75,
                98,
                126,
                156,
                192,
                225,
                265
            };
            Color32[] palette =
            {
                new Color32(157, 155, 111, 255),
                new Color32(153, 151, 109, 255),
                new Color32(103, 124, 71, 255),
                new Color32(111, 132, 80, 255),
                new Color32(100, 120, 74, 255),
                new Color32(102, 123, 83, 255),
                new Color32(95, 116, 90, 255),
                new Color32(95, 120, 105, 255),
                new Color32(103, 127, 116, 255),
                new Color32(100, 124, 117, 255),
                new Color32(115, 139, 136, 255),
                new Color32(114, 139, 136, 255),
                new Color32(118, 145, 150, 255),
                new Color32(115, 141, 149, 255)
            };
            for (int ring = 0; ring < distance.Length; ring++)
                for (int i = 0; i < slices; i++)
                {
                    float a = angles[i];
                    var direction = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    float edge = Mathf.Min(halfX / Mathf.Max(.0001f, Mathf.Abs(direction.x)), halfZ / Mathf.Max(.0001f, Mathf.Abs(direction.z)));
                    float offset = distance[ring];
                    var p = centre + direction * (edge + offset);
                    float undulation = Mathf.PerlinNoise(p.x * .043f + 17, p.z * .04f + 4);
                    p.y += Elevation(p, offset);
                    float slope = (Elevation(p + new Vector3(.7f, 0, -.4f), offset) - Elevation(p, offset)) / .8f;
                    float aspectLight = Mathf.Clamp(.97f - slope * .28f, .79f, 1.11f);
                    var tint = (Color)palette[ring] * (.92f + .13f * undulation) * aspectLight;
                    // The untextured apron is the only part allowed to extend below a Side view.
                    // Store its base elevation separately from the scenery's raised vertices.
                    Add(p, tint, new Vector2(-1, centre.y));
                    if (ring == 0)
                        continue;
                    int previous = (ring - 1) * slices + i, next = (ring - 1) * slices + (i + 1) % slices;
                    Quad(solid, previous, previous + slices, next + slices, next);
                }

            // Open stand of trees around the field; the back rows merge into the distant wooded ridge.
            for (int layer = 0; layer < 3; layer++)
            {
                int count = layer == 0 ? 52 : layer == 1 ? 100 : 160;
                for (int i = 0; i < count; i++)
                {
                    float a = (i + Range(-.43f, .43f)) * Mathf.PI * 2 / count;
                    var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    float edge = Mathf.Min(halfX / Mathf.Max(.001f, Mathf.Abs(dir.x)), halfZ / Mathf.Max(.001f, Mathf.Abs(dir.z)));
                    float offset = Range(6, 18) + layer * 23;
                    if (dir.z > .69f && layer == 0)
                        offset += 17 * (1 - Mathf.Abs(dir.x));
                    var p = centre + dir * (edge + offset);
                    float azimuth = Mathf.Repeat(a, 2 * Mathf.PI);
                    int sector = Mathf.Min(slices - 1, Mathf.FloorToInt(azimuth / step));
                    if (azimuth < angles[sector])
                        sector--;
                    else if (azimuth >= angles[sector + 1])
                        sector++;
                    float height = Range(4.5f, 9.5f) * (1 + layer * .09f);
                    // The texture has a transparent gutter at the foot of its trunk.
                    p.y = MeadowHeight(p, (sector + slices) % slices) - height * .026f;
                    bool pine = random.NextDouble() < .46;
                    float yaw = Range(0, 180);
                    float warmth = Mathf.PerlinNoise(p.x * .08f + 9, p.z * .08f + 8);
                    var cool = new Color(.65f, .84f, .97f);
                    var warm = new Color(1, .986f, .66f);
                    var tint = Color.Lerp(cool, warm, Mathf.Clamp01(warmth + (pine ? -.25f : .20f)));
                    tint *= Range(.90f, 1.08f);
                    if (layer < 2 && i % 3 != 0)
                    {
                        float radius = Range(1.0f, 2.8f);
                        var foot = p + dir * Range(-1.0f, 1.0f);
                        for (int k = 0; k < 2; k++)
                        {
                            Vector3 span = Quaternion.Euler(0, yaw + 90 * k, 0) * Vector3.right * radius;
                            int q = vertices.Count;
                            var lift = Vector3.up * radius * .8f;
                            // Understory uses only the crown part of the atlas.
                            var bush = Color.Lerp(new Color(.77f, .82f, .64f), new Color(.95f, .94f, .74f), Range(0, 1));
                            Add(foot - span, bush, new Vector2(.008f, .40f));
                            Add(foot + span, bush, new Vector2(.493f, .40f));
                            Add(foot + span + lift, bush, new Vector2(.493f, .99f));
                            Add(foot - span + lift, bush, new Vector2(.008f, .99f));
                            Quad(leaves, q, q + 1, q + 2, q + 3);
                        }
                    }

                    // Reduce distant overdraw. Variation in crown width and orientation is stable
                    // per tree, so no billboard, camera-dependent randomisation or frame allocations.
                    int planes = layer == 2 ? 2 : 3;
                    float width = height * ((pine ? .48f : .56f) + .14f * Mathf.Sin(yaw));
                    bool mirror = i % 2 == 0;
                    float u = pine ? .5f : 0;
                    float left = u + (mirror ? .499f : .001f);
                    float rightEdge = u + (mirror ? .001f : .499f);
                    for (int k = 0; k < planes; k++)
                    {
                        var right = Quaternion.Euler(0, yaw + 180f / planes * k, 0) * Vector3.right * width;
                        var top = Vector3.up * height;
                        int v = vertices.Count;
                        Add(p - right, tint * .78f, new Vector2(left, 0));
                        Add(p + right, tint * .78f, new Vector2(rightEdge, 0));
                        Add(p + right + top, tint, new Vector2(rightEdge, 1));
                        Add(p - right + top, tint, new Vector2(left, 1));
                        Quad(leaves, v, v + 1, v + 2, v + 3);
                    }
                }
            }

            // Interpolate the actual apron triangles, including between distant height samples.
            float MeadowHeight(Vector3 p, int i)
            {
                int j = (i + 1) % slices;
                for (int ring = 1; ring < distance.Length; ring++)
                {
                    int a = (ring - 1) * slices + i, b = ring * slices + i, c = ring * slices + j, e = (ring - 1) * slices + j;
                    if (Height(a, b, c, out float y) || Height(a, c, e, out y))
                        return y;
                }

                return centre.y;
                bool Height(int ia, int ib, int ic, out float y)
                {
                    Vector3 a = vertices[ia], b = vertices[ib] - a, c = vertices[ic] - a, delta = p - a;
                    float det = b.x * c.z - c.x * b.z;
                    float u = (delta.x * c.z - c.x * delta.z) / det, v = (b.x * delta.z - delta.x * b.z) / det;
                    y = a.y + u * b.y + v * c.y;
                    return u >= -.0001f && v >= -.0001f && u + v <= 1.0001f;
                }
            }

            // Low practice-ground boundary stakes and sagging cord sit outside every playable edge.
            var corners = new[]
            {
                centre + new Vector3(-halfX - .45f, 0, -halfZ - .45f),
                centre + new Vector3(-halfX - .45f, 0, halfZ + .45f),
                centre + new Vector3(halfX + .45f, 0, halfZ + .45f),
                centre + new Vector3(halfX + .45f, 0, -halfZ - .45f)
            };
            for (int side = 0; side < 4; side++)
            {
                Vector3 a = corners[side], b = corners[(side + 1) % 4];
                int spans = Mathf.CeilToInt(Vector3.Distance(a, b) / 4.7f);
                for (int i = 0; i < spans; i++)
                {
                    var p = Vector3.Lerp(a, b, (float)i / spans);
                    var e = Vector3.Lerp(a, b, (float)(i + 1) / spans);
                    Beam(p, p + Vector3.up * .48f, .034f, new Color32(148, 132, 102, 255));
                    Vector3 s = p + Vector3.up * .37f, t = e + Vector3.up * .37f, mid = (s + t) * .5f - Vector3.up * .055f;
                    Beam(s, mid, .009f, new Color32(174, 158, 125, 255));
                    Beam(mid, t, .009f, new Color32(174, 158, 125, 255));
                }
            }

            // Sparse individual blades break up the silhouette close to the camera. The analytic
            // shader carries distant turf detail. Bare ground and putting turf get no geometry.
            // Concentrate some tufts near the two grassy addresses. Keep the same total
            // tuft budget and an open patch immediately under the ball.
            var fairwayStart = SceneCoordinates.ToVector3(terrain.RepresentativeStart(LieType.Fairway));
            var roughStart = SceneCoordinates.ToVector3(terrain.RepresentativeStart(LieType.Rough));
            for (int i = 0; i < 3400; i++)
            {
                var p = i < 800
                    ? (i % 2 == 0 ? fairwayStart : roughStart) + new Vector3(Range(-1.1f, 1.1f), 0, Range(-.8f, 1.55f))
                    : centre + new Vector3(Range(-halfX, halfX), 0, Range(-halfZ, halfZ));
                if ((p - fairwayStart).sqrMagnitude < .012f || (p - roughStart).sqrMagnitude < .012f)
                    continue;
                var surface = terrain.Sample(p.x, p.z)?.Surface;
                bool rough = surface == TerrainSurface.Rough;
                if (!rough && surface != TerrainSurface.Fairway)
                    continue;
                var tint = rough ? new Color(.31f, .425f, .22f) : new Color(.428f, .55f, .27f);
                for (int j = 0; j < 4; j++)
                {
                    Vector3 foot = p + new Vector3(Range(-.035f, .035f), 0, Range(-.035f, .035f));
                    if (terrain.Sample(foot.x, foot.z)?.Surface != surface)
                        continue;
                    var axis = Quaternion.Euler(0, Range(0, 180), 0) * Vector3.right;
                    float h = (rough ? .034f : .013f) * Range(.55f, 1.22f);
                    int index = vertices.Count;
                    Add(foot - axis * h * .10f, tint * .78f, Vector2.zero);
                    Add(foot + axis * h * .10f, tint * .86f, Vector2.zero);
                    Add(foot + Vector3.up * h + axis * h * .38f, tint * 1.18f, Vector2.zero);
                    solid.Add(index);
                    solid.Add(index + 1);
                    solid.Add(index + 2);
                }
            }

            scenery = new Mesh
            {
                name = "Practice ground scenery",
                hideFlags = HideFlags.DontSave
            };
            scenery.SetVertices(vertices);
            scenery.SetColors(colours);
            scenery.SetUVs(0, uvs);
            scenery.subMeshCount = 2;
            scenery.SetTriangles(solid, 0);
            scenery.SetTriangles(leaves, 1);
            scenery.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = scenery;
            void Add(Vector3 p, Color c, Vector2 uv)
            {
                vertices.Add(p);
                c.a = 1;
                colours.Add(c);
                uvs.Add(uv);
            }

            float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            void Beam(Vector3 start, Vector3 end, float radius, Color c)
            {
                int index = vertices.Count;
                var axis = (end - start).normalized;
                var across = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized * radius;
                for (int j = 0; j < 6; j++)
                {
                    var v = Quaternion.AngleAxis(j * 60, axis) * across;
                    var col = c * (.85f + .15f * Mathf.Cos(j));
                    Add(start + v, col, Vector2.zero);
                    Add(end + v, col, Vector2.zero);
                    int k = index + j * 2, l = index + ((j + 1) % 6) * 2;
                    Quad(solid, k, k + 1, l + 1, l);
                }
            }
        }

        private static void Quad(List<int> indices, int a, int b, int c, int d)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
            indices.Add(a);
            indices.Add(c);
            indices.Add(d);
        }

        private static float Elevation(Vector3 p, float offset)
        {
            float n = Mathf.PerlinNoise(p.x * .035f + 9, p.z * .031f + 7);
            float ridge = Mathf.PerlinNoise(p.x * .008f + 13, p.z * .008f + 19);
            float hill = .001f + Mathf.SmoothStep(0, 1, offset / 18) * (n * 2 - .55f);
            float far = Mathf.SmoothStep(0, 1, (offset - 70) / 95);
            float angle = Mathf.Atan2(p.x, p.z);
            // Long overlapping ridgelines soften with distance. Keep the horizon open above the pin.
            float skyline = .14f + .044f * Mathf.Cos(3 * angle + .8f) + .035f * Mathf.Sin(6 * angle - .7f) + .008f * Mathf.Sin(13 * angle + .4f);
            return hill + Mathf.Max(0, offset - 23) * Mathf.Lerp(.035f + .23f * ridge + .055f * n, skyline, far);
        }

        private void OnDisable()
        {
            if (!scenery)
                return;
            GetComponent<MeshFilter>().sharedMesh = null;
            if (Application.isPlaying)
                Destroy(scenery);
            else
                DestroyImmediate(scenery);
        }
    }
}
