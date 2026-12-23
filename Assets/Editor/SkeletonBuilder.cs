using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the skeleton defender out of simple shapes. The joints it makes are the
/// ones <see cref="DefenderBody"/> poses and <see cref="DefenderAI"/> raises.
/// </summary>
public static class SkeletonBuilder
{
    private static Material bone, dark, eyes, cloth;

    [MenuItem("Full Court/Rebuild Skeleton")]
    public static void Build()
    {
        DefenderAI defender = Object.FindAnyObjectByType<DefenderAI>();
        foreach (DefenderBody old in defender.GetComponentsInChildren<DefenderBody>())
            Object.DestroyImmediate(old.gameObject);

        bone = CourtBuilder.Paint("Bone", new Color(0.87f, 0.82f, 0.68f), 0.25f);
        dark = CourtBuilder.Paint("Eye Socket", new Color(0.05f, 0.04f, 0.05f), 0.1f);
        eyes = CourtBuilder.Glow("Eye Glow", new Color(1f, 0.35f, 0.08f), 2f);
        cloth = CourtBuilder.Paint("Headband", new Color(0.4f, 0.14f, 0.62f), 0.1f);

        Transform body = new GameObject("Skeleton").transform;
        body.SetParent(defender.transform, false);

        Transform hips = Joint(body, "Hips", new Vector3(0f, DefenderBody.StandingHeight, 0f));
        Ball(hips, "Pelvis", Vector3.zero, new Vector3(0.27f, 0.12f, 0.15f));
        BuildLeg(hips, -1f, "L");
        BuildLeg(hips, 1f, "R");

        Transform chest = Joint(hips, "Chest", new Vector3(0f, 0.08f, 0f));
        for (int i = 0; i < 9; i++)
            Ball(chest, "Vertebra", new Vector3(0f, 0.02f + i * 0.055f, -0.02f), new Vector3(0.06f, 0.045f, 0.06f));
        BuildRibs(chest);

        Transform head = Joint(chest, "Head", new Vector3(0f, 0.55f, 0f));
        BuildSkull(head);
        BuildArm(chest, -1f, "L");
        BuildArm(chest, 1f, "R");

        body.gameObject.AddComponent<DefenderBody>();
        EditorSceneManager.MarkSceneDirty(body.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    private static void BuildLeg(Transform hips, float side, string letter)
    {
        Transform hip = Joint(hips, "Hip_" + letter, new Vector3(side * 0.11f, -0.02f, 0f));
        Limb(hip, "Thigh", DefenderBody.ThighLength, 0.055f);
        Transform knee = Joint(hip, "Knee_" + letter, Vector3.down * DefenderBody.ThighLength);
        Ball(knee, "Kneecap", new Vector3(0f, 0f, 0.02f), Vector3.one * 0.085f);
        Limb(knee, "Shin", DefenderBody.ShinLength, 0.045f);
        Transform ankle = Joint(knee, "Ankle_" + letter, Vector3.down * DefenderBody.ShinLength);
        Ball(ankle, "Heel", new Vector3(0f, -0.02f, -0.02f), new Vector3(0.07f, 0.07f, 0.09f));
        for (int toe = -1; toe <= 1; toe++)
            Bar(ankle, "Toe", new Vector3(toe * 0.015f, -0.03f, 0.02f), new Vector3(toe * 0.045f, -0.05f, 0.19f), 0.026f);
    }

    private static void BuildArm(Transform chest, float side, string letter)
    {
        Bar(chest, "Collarbone", new Vector3(0f, 0.46f, 0.05f), new Vector3(side * 0.2f, 0.45f, 0f), 0.028f);
        Transform shoulder = Joint(chest, "Shoulder_" + letter, new Vector3(side * 0.21f, 0.44f, 0f));
        Ball(shoulder, "Shoulder", Vector3.zero, Vector3.one * 0.08f);
        Limb(shoulder, "Upper Arm", 0.3f, 0.042f);
        Transform elbow = Joint(shoulder, "Elbow_" + letter, Vector3.down * 0.3f);
        Ball(elbow, "Elbow", Vector3.zero, Vector3.one * 0.062f);
        Limb(elbow, "Forearm", 0.27f, 0.034f);
        Transform wrist = Joint(elbow, "Wrist_" + letter, Vector3.down * 0.27f);
        Ball(wrist, "Palm", Vector3.down * 0.045f, new Vector3(0.085f, 0.09f, 0.035f));
        for (int finger = 0; finger < 4; finger++)
        {
            float across = (finger - 1.5f) * 0.024f;
            Bar(wrist, "Finger", new Vector3(across, -0.075f, 0f), new Vector3(across * 1.9f, -0.17f, 0.015f), 0.017f);
        }
        Bar(wrist, "Thumb", new Vector3(-side * 0.03f, -0.03f, 0f), new Vector3(-side * 0.085f, -0.085f, 0.02f), 0.019f);
    }

    private static void BuildRibs(Transform chest)
    {
        // Each rib is a ring with a gap at the front, flattened from front to back.
        Mesh rib = CourtBuilder.SaveMesh("Rib", CourtBuilder.Ring(1f, 0.085f, 24f, 336f, 24, 6));
        float[] widths = { 0.12f, 0.145f, 0.155f, 0.15f, 0.125f };
        for (int i = 0; i < widths.Length; i++)
        {
            GameObject ring = CourtBuilder.Shape(chest, "Rib", rib, new Vector3(0f, 0.16f + i * 0.062f, 0.045f), bone);
            ring.transform.localScale = new Vector3(widths[i], widths[i], widths[i] * 0.68f);
            ring.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
        }
        Bar(chest, "Breastbone", new Vector3(0f, 0.2f, 0.13f), new Vector3(0f, 0.44f, 0.11f), 0.04f);
    }

    private static void BuildSkull(Transform head)
    {
        Ball(head, "Skull", new Vector3(0f, 0.13f, 0f), new Vector3(0.21f, 0.23f, 0.25f));
        Ball(head, "Cheeks", new Vector3(0f, 0.065f, 0.055f), new Vector3(0.165f, 0.12f, 0.14f));
        CourtBuilder.Box(head, "Jaw", new Vector3(0f, -0.01f, 0.06f), new Vector3(0.105f, 0.04f, 0.1f), bone);
        for (int tooth = 0; tooth < 5; tooth++)
            CourtBuilder.Box(head, "Tooth", new Vector3((tooth - 2) * 0.019f, 0.018f, 0.108f), new Vector3(0.014f, 0.024f, 0.012f), bone);
        foreach (float side in new[] { -1f, 1f })
        {
            CourtBuilder.Primitive(head, "Eye Socket", PrimitiveType.Sphere, new Vector3(side * 0.046f, 0.105f, 0.108f), new Vector3(0.062f, 0.058f, 0.04f), dark);
            CourtBuilder.Primitive(head, "Eye", PrimitiveType.Sphere, new Vector3(side * 0.046f, 0.105f, 0.124f), Vector3.one * 0.018f, eyes);
        }
        CourtBuilder.Primitive(head, "Nose", PrimitiveType.Sphere, new Vector3(0f, 0.062f, 0.121f), new Vector3(0.024f, 0.034f, 0.02f), dark);
        CourtBuilder.Primitive(head, "Headband", PrimitiveType.Cylinder, new Vector3(0f, 0.17f, 0f), new Vector3(0.213f, 0.016f, 0.25f), cloth)
            .transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);
    }

    // ---------- Pieces ----------

    private static Transform Joint(Transform parent, string name, Vector3 position)
    {
        Transform joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.localPosition = position;
        return joint;
    }

    private static void Ball(Transform parent, string name, Vector3 position, Vector3 size) =>
        CourtBuilder.Primitive(parent, name, PrimitiveType.Sphere, position, size, bone);

    /// <summary>A long bone hanging down from a joint, thicker at both ends.</summary>
    private static void Limb(Transform joint, string name, float length, float thickness)
    {
        Bar(joint, name, Vector3.zero, Vector3.down * length, thickness);
        Ball(joint, name + " End", Vector3.down * (length - 0.02f), Vector3.one * (thickness * 1.5f));
    }

    private static void Bar(Transform parent, string name, Vector3 from, Vector3 to, float thickness)
    {
        float length = Vector3.Distance(from, to);
        GameObject bar = CourtBuilder.Primitive(parent, name, PrimitiveType.Capsule, (from + to) / 2f,
            new Vector3(thickness, (length + thickness) / 2f, thickness), bone);
        bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
    }
}
