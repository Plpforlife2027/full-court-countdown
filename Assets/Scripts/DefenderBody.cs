using UnityEngine;

/// <summary>
/// Poses the skeleton every frame: a low guarding stance, side steps while it
/// moves, and straighter legs in the air. <see cref="DefenderAI"/> runs later in
/// the frame and raises the arms on top of this when it jumps at a shot.
/// </summary>
public class DefenderBody : MonoBehaviour
{
    public const float ThighLength = 0.44f, ShinLength = 0.42f, AnkleHeight = 0.07f;
    public const float StandingHeight = ThighLength + ShinLength + AnkleHeight;

    [SerializeField] private float crouchAngle = 27f;
    [SerializeField] private float stepLength = 0.55f;

    private Transform hips, chest, head;
    private Transform hipL, kneeL, ankleL, hipR, kneeR, ankleR;
    private Transform shoulderL, elbowL, wristL, shoulderR, elbowR, wristR;
    private Vector3 lastPosition;
    private float floorHeight, stepPhase, moving, sideways;

    private void Awake()
    {
        hips = transform.Find("Hips");
        chest = hips.Find("Chest");
        head = chest.Find("Head");
        FindLimb(hips, "Hip_L", "Knee_L", "Ankle_L", out hipL, out kneeL, out ankleL);
        FindLimb(hips, "Hip_R", "Knee_R", "Ankle_R", out hipR, out kneeR, out ankleR);
        FindLimb(chest, "Shoulder_L", "Elbow_L", "Wrist_L", out shoulderL, out elbowL, out wristL);
        FindLimb(chest, "Shoulder_R", "Elbow_R", "Wrist_R", out shoulderR, out elbowR, out wristR);
        lastPosition = transform.position;
        floorHeight = transform.position.y;
    }

    private static void FindLimb(Transform parent, string first, string second, string third,
        out Transform a, out Transform b, out Transform c)
    {
        a = parent.Find(first);
        b = a.Find(second);
        c = b.Find(third);
    }

    private void Update()
    {
        Vector3 step = transform.position - lastPosition;
        lastPosition = transform.position;
        float inAir = Mathf.Clamp01((transform.position.y - floorHeight) / 0.25f);
        step.y = 0f;

        // How fast it's going, smoothed, because the defender moves in physics steps.
        if (Time.deltaTime > 0f)
        {
            float blend = 1f - Mathf.Exp(-10f * Time.deltaTime);
            moving = Mathf.Lerp(moving, Mathf.Clamp01(step.magnitude / Time.deltaTime / 1.5f), blend);
            sideways = Mathf.Lerp(sideways, Mathf.Clamp(Vector3.Dot(step, transform.right) / Time.deltaTime, -1f, 1f), blend);
        }
        stepPhase += step.magnitude / stepLength * Mathf.PI;

        float breath = Mathf.Sin(Time.time * 2.4f);
        float crouch = Mathf.Lerp(crouchAngle + breath * 1.5f, 8f, inAir);
        PoseLeg(hipL, kneeL, ankleL, -1f, crouch, Mathf.Sin(stepPhase));
        PoseLeg(hipR, kneeR, ankleR, 1f, crouch, -Mathf.Sin(stepPhase));

        // Bent legs are shorter, so the hips come down by as much and the feet stay on the floor.
        float height = (ThighLength + ShinLength) * Mathf.Cos(crouch * Mathf.Deg2Rad) + AnkleHeight;
        hips.localPosition = new Vector3(0f, height, 0f);
        chest.localRotation = Quaternion.Euler(Mathf.Lerp(16f, 2f, inAir), 0f, -sideways * 6f);
        head.localRotation = Quaternion.Euler(Mathf.Lerp(-12f, -20f, inAir), 0f, sideways * 4f);

        PoseArm(shoulderL, elbowL, wristL, -1f, breath);
        PoseArm(shoulderR, elbowR, wristR, 1f, -breath);
    }

    private void PoseLeg(Transform hip, Transform knee, Transform ankle, float side, float crouch, float swing)
    {
        float lift = Mathf.Max(0f, swing) * 22f * moving;
        float spread = side * (9f + swing * 7f * moving);
        hip.localRotation = Quaternion.Euler(-crouch - lift, 0f, spread);
        knee.localRotation = Quaternion.Euler((crouch + lift) * 2f, 0f, 0f);
        ankle.localRotation = Quaternion.Euler(-crouch - lift, 0f, -spread);
    }

    private static void PoseArm(Transform shoulder, Transform elbow, Transform wrist, float side, float breath)
    {
        shoulder.localRotation = Quaternion.Euler(-22f, 0f, side * (52f + breath * 3f));
        elbow.localRotation = Quaternion.Euler(-28f, 0f, side * (48f + breath * 5f));
        wrist.localRotation = Quaternion.Euler(-10f, 0f, side * 10f);
    }
}
