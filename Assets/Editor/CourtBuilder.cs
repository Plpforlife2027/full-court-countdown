using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds everything you see in the arena from code: the floor and its lines,
/// both hoops, the stands and the ball. Run it again from the Full Court menu
/// after changing a number here; it replaces what it built before.
/// </summary>
public static class CourtBuilder
{
    private const string Art = "Assets/Art/";
    private const float HalfWidth = 7.5f, HalfLength = 10.9f, RimHeight = 2.86f, RimRadius = 0.5f;

    private static readonly Color Purple = new Color(0.27f, 0.11f, 0.42f);
    private static readonly Color Gold = new Color(0.95f, 0.68f, 0.16f);
    private static readonly Color Night = new Color(0.05f, 0.05f, 0.08f);

    [MenuItem("Full Court/Rebuild Court")]
    public static void Build()
    {
        foreach (string folder in new[] { "Materials", "Meshes", "Textures" })
            Directory.CreateDirectory(Art + folder);

        GameObject old = GameObject.Find("Court");
        if (old != null)
            Object.DestroyImmediate(old);
        Transform court = new GameObject("Court").transform;

        BuildFloor(court);
        // The hoops stand where the score gates are.
        BuildHoop(court, "Hoop", new Vector3(0.16f, 0f, 9.31f), 0f);
        BuildHoop(court, "Far Hoop", new Vector3(-0.13f, 0f, -9.78f), 180f);
        BuildStands(court);
        DressBall();

        foreach (Transform part in court.GetComponentsInChildren<Transform>())
            part.gameObject.isStatic = true;
        EditorSceneManager.MarkSceneDirty(court.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    // ---------- Floor ----------

    private static void BuildFloor(Transform court)
    {
        Material apron = Paint("Apron", new Color(0.1f, 0.09f, 0.2f), 0.35f);
        Box(court, "Apron", new Vector3(0f, -0.06f, 0f), new Vector3(22.8f, 0.1f, 32.8f), apron);

        Material wood = Paint("Court Floor", Color.white, 0.55f);
        wood.mainTexture = SaveTexture("Court Floor", DrawFloor(), 4096);
        var floor = new GameObject("Floor", typeof(MeshFilter), typeof(MeshRenderer));
        floor.transform.SetParent(court, false);
        floor.GetComponent<MeshFilter>().sharedMesh = SaveMesh("Court Floor", FlatQuad(HalfWidth, HalfLength));
        floor.GetComponent<MeshRenderer>().sharedMaterial = wood;
    }

    private static Texture2D DrawFloor()
    {
        const int perMeter = 100;
        int width = (int)(HalfWidth * 2 * perMeter), height = (int)(HalfLength * 2 * perMeter);
        var random = new System.Random(3);
        var shades = new Dictionary<int, float>();
        var pixels = new Color[width * height];
        for (int py = 0; py < height; py++)
        {
            for (int px = 0; px < width; px++)
            {
                float x = (px + 0.5f) / perMeter - HalfWidth, z = (py + 0.5f) / perMeter - HalfLength;

                // Planks run along the court, 12 cm wide, each a slightly different brown.
                int row = px / 12;
                int plank = (py + row * 97) / 180;
                int key = row * 1000 + plank;
                if (!shades.TryGetValue(key, out float shade))
                    shades[key] = shade = 0.92f + 0.12f * (float)random.NextDouble();
                bool gap = px % 12 == 0 || (py + row * 97) % 180 == 0;
                Color color = new Color(0.80f, 0.56f, 0.32f) * (gap ? 0.8f : shade);

                Color? paint = LineOrPaint(x, z);
                if (paint.HasValue)
                    color = paint.Value * (gap ? 0.94f : 1f);
                color.a = 1f;
                pixels[py * width + px] = color;
            }
        }

        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    /// <summary>The color painted at a spot on the court, or null for bare wood.</summary>
    private static Color? LineOrPaint(float x, float z)
    {
        const float line = 0.03f, keyHalfWidth = 1.9f, freeThrow = 5.1f, circle = 1.5f;
        float far = Mathf.Abs(z), side = Mathf.Abs(x), hoop = 9.5f;
        float toCenter = Mathf.Sqrt(x * x + z * z);
        float toFreeThrow = Mathf.Sqrt(x * x + (far - freeThrow) * (far - freeThrow));
        float toHoop = Mathf.Sqrt(x * x + (far - hoop) * (far - hoop));

        bool white =
            side > HalfWidth - line * 2 || far > HalfLength - line * 2 // edge
            || far < line                                             // half-court line
            || Mathf.Abs(toCenter - 1.95f) < line                     // center circle
            || (far >= freeThrow && Mathf.Abs(side - keyHalfWidth) < line)
            || (side <= keyHalfWidth && Mathf.Abs(far - freeThrow) < line)
            || (far <= freeThrow && Mathf.Abs(toFreeThrow - circle) < line)
            || (far < hoop && Mathf.Abs(toHoop - 6.4f) < line)        // three-point line
            || (far >= hoop && Mathf.Abs(side - 6.4f) < line);
        if (white)
            return new Color(0.96f, 0.95f, 0.92f);
        if (far > freeThrow && side < keyHalfWidth)
            return Purple;
        return null;
    }

    // ---------- Hoops ----------

    private static void BuildHoop(Transform court, string name, Vector3 position, float turn)
    {
        Material metal = Paint("Hoop Stand", new Color(0.13f, 0.13f, 0.16f), 0.4f);
        Material orange = Paint("Rim", new Color(0.93f, 0.28f, 0.06f), 0.5f);
        Material cream = Paint("Backboard Edge", new Color(0.93f, 0.93f, 0.93f), 0.3f);
        Material glass = Glass("Backboard Glass", new Color(0.8f, 0.88f, 1f, 0.28f));

        Transform hoop = new GameObject(name).transform;
        hoop.SetParent(court, false);
        hoop.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f));

        // The board hangs behind the rim (+z), and the stand is behind that.
        const float board = RimRadius + 0.17f, boardWidth = 1.86f, boardHeight = 1.1f;
        float boardMiddle = RimHeight + 0.42f;
        AddSolid<BoxCollider>(Box(hoop, "Glass", new Vector3(0f, boardMiddle, board), new Vector3(boardWidth, boardHeight, 0.03f), glass));
        Frame(hoop, "Edge", new Vector3(0f, boardMiddle, board), boardWidth, boardHeight, 0.05f, cream);
        Frame(hoop, "Target", new Vector3(0f, RimHeight + 0.3f, board - 0.02f), 0.62f, 0.46f, 0.04f, cream);
        Box(hoop, "Bracket", new Vector3(0f, RimHeight - 0.02f, RimRadius + 0.08f), new Vector3(0.2f, 0.08f, 0.16f), orange);

        // The rim's own mesh is its collider, so the ball can still drop through the middle.
        Mesh rim = SaveMesh("Rim", Ring(RimRadius, 0.022f, 0f, 360f, 40, 8));
        AddSolid<MeshCollider>(Shape(hoop, "Rim", rim, new Vector3(0f, RimHeight, 0f), orange)).sharedMesh = rim;
        Shape(hoop, "Net", SaveMesh("Net", Net()), new Vector3(0f, RimHeight, 0f), cream);

        Box(hoop, "Arm", new Vector3(0f, RimHeight + 0.2f, 1.4f), new Vector3(0.14f, 0.16f, 1.4f), metal);
        AddSolid<BoxCollider>(Box(hoop, "Pole", new Vector3(0f, 1.55f, 2.05f), new Vector3(0.24f, 3.1f, 0.24f), metal));
        AddSolid<BoxCollider>(Box(hoop, "Padding", new Vector3(0f, 1f, 2.02f), new Vector3(0.5f, 2f, 0.5f), Paint("Padding", Purple, 0.2f)));
        AddSolid<BoxCollider>(Box(hoop, "Base", new Vector3(0f, 0.14f, 2.4f), new Vector3(1.2f, 0.28f, 1.5f), metal));
    }

    private static T AddSolid<T>(GameObject part) where T : Collider => part.AddComponent<T>();

    /// <summary>Four thin bars around a rectangle that faces the player.</summary>
    private static void Frame(Transform parent, string name, Vector3 middle, float width, float height, float bar, Material material)
    {
        Box(parent, name + " Top", middle + Vector3.up * (height / 2f), new Vector3(width + bar, bar, bar), material);
        Box(parent, name + " Bottom", middle - Vector3.up * (height / 2f), new Vector3(width + bar, bar, bar), material);
        Box(parent, name + " Left", middle - Vector3.right * (width / 2f), new Vector3(bar, height, bar), material);
        Box(parent, name + " Right", middle + Vector3.right * (width / 2f), new Vector3(bar, height, bar), material);
    }

    /// <summary>Crossing cords that get narrower towards the bottom.</summary>
    private static Mesh Net()
    {
        const int cords = 12, rows = 5;
        const float depth = 0.62f;
        Vector3 Knot(int column, int row)
        {
            float angle = (column + (row % 2) * 0.5f) * 2f * Mathf.PI / cords;
            float down = row / (float)rows;
            float radius = Mathf.Lerp(RimRadius, 0.33f, Mathf.Sqrt(down));
            return new Vector3(Mathf.Cos(angle) * radius, -down * depth, Mathf.Sin(angle) * radius);
        }

        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < cords; column++)
            {
                int left = row % 2 == 0 ? column - 1 : column;
                AddCord(vertices, triangles, Knot(column, row), Knot(left, row + 1), 0.007f);
                AddCord(vertices, triangles, Knot(column, row), Knot(left + 1, row + 1), 0.007f);
            }
        }
        return Finish(vertices, triangles);
    }

    private static void AddCord(List<Vector3> vertices, List<int> triangles, Vector3 from, Vector3 to, float radius)
    {
        Quaternion along = Quaternion.LookRotation(to - from);
        int start = vertices.Count;
        for (int i = 0; i < 4; i++)
        {
            Vector3 offset = along * Quaternion.Euler(0f, 0f, i * 90f) * Vector3.up * radius;
            vertices.Add(from + offset);
            vertices.Add(to + offset);
        }
        for (int i = 0; i < 4; i++)
        {
            int a = start + i * 2, b = start + (i + 1) % 4 * 2;
            triangles.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
        }
    }

    // ---------- Stands ----------

    private static void BuildStands(Transform court)
    {
        Material concrete = Paint("Concrete", new Color(0.16f, 0.16f, 0.2f), 0.1f);
        Material wall = Paint("Arena Wall", Night, 0.05f);
        Material gold = Glow("Gold Light", Gold, 0.9f);
        Material white = Glow("White Light", Color.white, 1.6f);
        Texture2D seats = SaveTexture("Seats", DrawSeats(), 256);

        Transform stands = new GameObject("Stands").transform;
        stands.SetParent(court, false);

        const int rows = 9;
        const float rowDepth = 0.95f, rowHeight = 0.5f, nearX = 11.2f, nearZ = 16.2f;
        for (int side = 0; side < 4; side++)
        {
            bool longSide = side % 2 == 0;
            float near = longSide ? nearX : nearZ;
            float length = longSide ? nearZ * 2f : (nearX + rows * rowDepth) * 2f;
            Transform block = new GameObject(longSide ? "Long Side" : "End").transform;
            block.SetParent(stands, false);
            block.localRotation = Quaternion.Euler(0f, 90f * side + 90f, 0f); // Its own +z points away from the court.

            Material seatRow = Paint(longSide ? "Seats Long" : "Seats End", Color.white, 0.2f);
            seatRow.mainTexture = seats;
            seatRow.mainTextureScale = new Vector2(Mathf.Round(length / 0.6f), 1f);

            for (int row = 0; row < rows; row++)
            {
                float top = 0.9f + row * rowHeight, z = near + (row + 0.5f) * rowDepth;
                Box(block, "Step", new Vector3(0f, top / 2f, z), new Vector3(length, top, rowDepth), concrete);
                Box(block, "Seats", new Vector3(0f, top + 0.27f, z + 0.25f), new Vector3(length - 0.6f, 0.54f, 0.1f), seatRow);
            }

            // The end stands fill the corners, so the long walls have to reach behind them.
            float back = near + rows * rowDepth;
            float wallLength = longSide ? (nearZ + rows * rowDepth) * 2f : length;
            Box(block, "Wall", new Vector3(0f, 6f, back + 0.1f), new Vector3(wallLength, 12f, 0.2f), wall);
            Box(block, "Light Strip", new Vector3(0f, 0.86f, near - 0.03f), new Vector3(length, 0.06f, 0.06f), gold);
            Box(block, "Upper Light Strip", new Vector3(0f, 7.2f, back - 0.03f), new Vector3(wallLength, 0.1f, 0.06f), gold);
        }

        BuildCeiling(stands, wall, white);

        // The light comes from above the ceiling, so the building itself must not shade the court.
        foreach (Renderer part in stands.GetComponentsInChildren<Renderer>())
            part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void BuildCeiling(Transform stands, Material wall, Material white)
    {
        Box(stands, "Ceiling", new Vector3(0f, 12.1f, 0f), new Vector3(42f, 0.2f, 52f), wall);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z++)
                Box(stands, "Lamp", new Vector3(x * 4.5f, 11.8f, z * 8f), new Vector3(1.2f, 0.2f, 5f), white);
    }

    private static Texture2D DrawSeats()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool seat = x > 5 && x < 58 && y < 60;
                bool lit = seat && y > 52;
                texture.SetPixel(x, y, lit ? new Color(0.4f, 0.22f, 0.6f) : seat ? Purple : Night);
            }
        }
        texture.Apply();
        return texture;
    }

    // ---------- Ball ----------

    private static void DressBall()
    {
        GameObject ball = GameObject.Find("Playable Basketball");
        if (ball == null)
            return;

        float radius = ball.GetComponent<SphereCollider>().radius;
        ball.GetComponent<SphereCollider>().sharedMaterial = BouncyRubber();
        ball.transform.localScale = Vector3.one * 2.6f;
        ball.GetComponent<MeshFilter>().sharedMesh = SaveMesh("Basketball", Sphere(radius, 48, 32));
        Material leather = Paint("Basketball", Color.white, 0.25f);
        leather.mainTexture = SaveTexture("Basketball", DrawBall(), 1024);
        ball.GetComponent<MeshRenderer>().sharedMaterials = new[] { leather };
    }

    /// <summary>The ball bounces the same off the floor, the rim and the backboard, so only the ball needs this.</summary>
    private static PhysicsMaterial BouncyRubber()
    {
        const string path = Art + "Materials/Basketball Bounce.physicMaterial";
        var rubber = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if (rubber == null)
        {
            rubber = new PhysicsMaterial();
            AssetDatabase.CreateAsset(rubber, path);
        }
        rubber.bounciness = 0.6f;
        rubber.bounceCombine = PhysicsMaterialCombine.Maximum;
        EditorUtility.SetDirty(rubber);
        return rubber;
    }

    private static Texture2D DrawBall()
    {
        const int width = 1024, height = 512;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        for (int py = 0; py < height; py++)
        {
            for (int px = 0; px < width; px++)
            {
                float around = (px + 0.5f) / width * 2f * Mathf.PI, up = ((py + 0.5f) / height - 0.5f) * Mathf.PI;
                var point = new Vector3(Mathf.Cos(up) * Mathf.Cos(around), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(around));

                // Two seams straight around the ball, and two curved ones at the sides.
                float curve = Vector2.Distance(new Vector2(Mathf.Abs(point.x), point.y * 0.92f), new Vector2(1.12f, 0f));
                bool seam = Mathf.Abs(point.y) < 0.018f || Mathf.Abs(point.z) < 0.018f || Mathf.Abs(curve - 0.72f) < 0.016f;
                bool pebble = (px / 4 + py / 4) % 2 == 0;
                Color skin = new Color(0.83f, 0.38f, 0.13f) * (pebble ? 1f : 0.95f);
                texture.SetPixel(px, py, seam ? new Color(0.07f, 0.05f, 0.05f) : skin);
            }
        }
        texture.Apply();
        return texture;
    }

    // ---------- Shapes ----------

    public static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material) =>
        Primitive(parent, name, PrimitiveType.Cube, position, size, material);

    /// <summary>A built-in shape without its collider. The few parts that should stop the ball get one from AddSolid.</summary>
    public static GameObject Primitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size, Material material)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(shape.GetComponent<Collider>());
        shape.name = name;
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position;
        shape.transform.localScale = size;
        shape.GetComponent<Renderer>().sharedMaterial = material;
        return shape;
    }

    public static GameObject Shape(Transform parent, string name, Mesh mesh, Vector3 position, Material material)
    {
        var shape = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position;
        shape.GetComponent<MeshFilter>().sharedMesh = mesh;
        shape.GetComponent<MeshRenderer>().sharedMaterial = material;
        return shape;
    }

    private static Mesh FlatQuad(float halfWidth, float halfLength)
    {
        var mesh = new Mesh
        {
            vertices = new[]
            {
                new Vector3(-halfWidth, 0f, -halfLength), new Vector3(-halfWidth, 0f, halfLength),
                new Vector3(halfWidth, 0f, halfLength), new Vector3(halfWidth, 0f, -halfLength),
            },
            uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
        mesh.RecalculateNormals();
        return mesh;
    }

    /// <summary>A round bar bent into a flat ring, or into part of one.</summary>
    public static Mesh Ring(float radius, float thickness, float fromAngle, float toAngle, int steps, int sides)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int i = 0; i <= steps; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, Mathf.Lerp(fromAngle, toAngle, i / (float)steps), 0f);
            for (int s = 0; s < sides; s++)
            {
                float angle = s * 2f * Mathf.PI / sides;
                vertices.Add(turn * new Vector3(0f, Mathf.Sin(angle) * thickness, radius + Mathf.Cos(angle) * thickness));
                if (i == steps)
                    continue;
                int a = i * sides + s, b = i * sides + (s + 1) % sides;
                triangles.AddRange(new[] { a, a + sides, b, b, a + sides, b + sides });
            }
        }
        return Finish(vertices, triangles);
    }

    private static Mesh Sphere(float radius, int around, int up)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        for (int y = 0; y <= up; y++)
        {
            for (int x = 0; x <= around; x++)
            {
                float u = x / (float)around, v = y / (float)up;
                float a = u * 2f * Mathf.PI, b = (v - 0.5f) * Mathf.PI;
                var point = new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a));
                vertices.Add(point * radius);
                normals.Add(point);
                uv.Add(new Vector2(u, v));
                if (x == around || y == up)
                    continue;
                int i = y * (around + 1) + x;
                triangles.AddRange(new[] { i, i + around + 1, i + 1, i + 1, i + around + 1, i + around + 2 });
            }
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }

    private static Mesh Finish(List<Vector3> vertices, List<int> triangles)
    {
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    // ---------- Saving ----------

    public static Material Paint(string name, Color color, float shine)
    {
        Material material = LoadOrCreate(name);
        material.color = color;
        material.SetFloat("_Glossiness", shine);
        return material;
    }

    public static Material Glow(string name, Color color, float strength)
    {
        Material material = Paint(name, color, 0f);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        material.SetColor("_EmissionColor", color * strength);
        return material;
    }

    private static Material Glass(string name, Color color)
    {
        Material material = Paint(name, color, 0.8f);
        material.SetFloat("_Mode", 3f); // Transparent
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return material;
    }

    private static Material LoadOrCreate(string name)
    {
        string path = Art + "Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard")) { enableInstancing = true };
            AssetDatabase.CreateAsset(material, path);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    public static Mesh SaveMesh(string name, Mesh mesh)
    {
        string path = Art + "Meshes/" + name + ".asset";
        mesh.name = name;
        mesh.RecalculateBounds();
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, saved); // Same file, so the scene keeps pointing at it.
        return saved;
    }

    private static Texture2D SaveTexture(string name, Texture2D texture, int largest)
    {
        string path = Art + "Textures/" + name + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.maxTextureSize = largest;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
