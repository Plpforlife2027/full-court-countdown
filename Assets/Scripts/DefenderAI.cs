using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class DefenderAI : MonoBehaviour
{
    [SerializeField] private GameRound round;
    [SerializeField] private Transform player;
    [SerializeField] private Transform hoop;
    [SerializeField] private Rigidbody ball;
    [SerializeField] private float shuffleSpeed = 2.8f;
    [SerializeField] private float guardDistance = 0.85f;
    [SerializeField] private float jumpHeight = 0.55f;
    [SerializeField] private float jumpDuration = 0.6f;

    private XRGrabInteractable grab;
    private Transform leftShoulder, leftElbow, leftWrist;
    private Transform rightShoulder, rightElbow, rightWrist;
    private float floorHeight;
    private float jumpStarted = float.NegativeInfinity;
    private float watchReleaseUntil = float.NegativeInfinity;
    private bool wasHeld;
    private bool fakeArmed = true;
    private float recoverAt = float.NegativeInfinity;

    private void Awake()
    {
        floorHeight = transform.position.y;
        grab = ball.GetComponent<XRGrabInteractable>();

        foreach (Transform bone in GetComponentsInChildren<Transform>())
        {
            switch (bone.name)
            {
                case "Shoulder_L": leftShoulder = bone; break;
                case "Elbow_L": leftElbow = bone; break;
                case "Wrist_L": leftWrist = bone; break;
                case "Shoulder_R": rightShoulder = bone; break;
                case "Elbow_R": rightElbow = bone; break;
                case "Wrist_R": rightWrist = bone; break;
            }
        }
    }

    private void FixedUpdate()
    {
        if (!round.IsPlaying)
        {
            wasHeld = false;
            fakeArmed = true;
            recoverAt = float.NegativeInfinity;
            watchReleaseUntil = float.NegativeInfinity;
            jumpStarted = float.NegativeInfinity;
            Vector3 restingPosition = transform.position;
            restingPosition.y = floorHeight;
            transform.position = restingPosition;
            return;
        }

        WatchForAttempt();

        Vector3 playerGround = player.position;
        playerGround.y = floorHeight;
        Vector3 hoopGround = hoop.position;
        hoopGround.y = floorHeight;
        Vector3 target = hoopGround + Vector3.ClampMagnitude(playerGround - hoopGround, guardDistance);
        target.x = Mathf.Clamp(target.x, -7f, 7f);
        target.z = Mathf.Clamp(target.z, -13f, 13f);

        Vector3 position = transform.position;
        position.y = floorHeight;
        if (Time.time >= recoverAt)
            position = Vector3.MoveTowards(position, target, shuffleSpeed * Time.fixedDeltaTime);

        float progress = (Time.time - jumpStarted) / jumpDuration;
        if (progress >= 0f && progress < 1f)
            position.y += Mathf.Sin(progress * Mathf.PI) * jumpHeight;

        transform.position = position;

        Vector3 facePlayer = playerGround - position;
        facePlayer.y = 0f;
        if (facePlayer.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(facePlayer);
    }

    private void WatchForAttempt()
    {
        bool held = grab != null && grab.isSelected;
        if (wasHeld && !held)
            watchReleaseUntil = Time.time + 0.25f;
        wasHeld = held;

        if (held)
        {
            float ballHeight = ball.position.y - player.position.y;
            Vector3 offset = ball.position - transform.position;
            offset.y = 0f;

            if (ballHeight < -0.35f)
                fakeArmed = true;

            if (fakeArmed && ballHeight > -0.10f && offset.sqrMagnitude < 2.25f
                && Time.time >= recoverAt)
            {
                fakeArmed = false;
                BeginContest();
            }
            return;
        }

        if (Time.time > watchReleaseUntil)
            return;

        Vector3 velocity = ball.linearVelocity;
        Vector3 toHoop = hoop.position - ball.position;
        Vector3 horizontalToHoop = new Vector3(toHoop.x, 0f, toHoop.z);
        bool shot = velocity.y > 0.5f
            && Vector3.Dot(velocity, horizontalToHoop.normalized) > 0.5f;
        bool dunk = horizontalToHoop.sqrMagnitude < 0.36f
            && toHoop.y < 0f && velocity.y < -1f;

        if (shot || dunk)
        {
            if (Time.time >= recoverAt)
                BeginContest();
            watchReleaseUntil = float.NegativeInfinity;
        }
    }

    private void BeginContest()
    {
        jumpStarted = Time.time;
        recoverAt = jumpStarted + jumpDuration + 0.55f;
    }

    private void LateUpdate()
    {
        float elapsed = Time.time - jumpStarted;
        if (!round.IsPlaying || elapsed < 0f || elapsed >= jumpDuration)
            return;

        float weight = Mathf.Clamp01(Mathf.Min(elapsed / 0.1f, (jumpDuration - elapsed) / 0.15f));
        Vector3 reach = Vector3.up + transform.forward * 0.3f;
        RaiseBone(leftShoulder, leftElbow, reach - transform.right * 0.25f, weight);
        RaiseBone(rightShoulder, rightElbow, reach + transform.right * 0.25f, weight);
        RaiseBone(leftElbow, leftWrist, reach, weight);
        RaiseBone(rightElbow, rightWrist, reach, weight);
    }

    private static void RaiseBone(Transform bone, Transform tip, Vector3 direction, float weight)
    {
        if (bone == null || tip == null)
            return;

        Vector3 current = tip.position - bone.position;
        if (current.sqrMagnitude < 0.0001f)
            return;

        Quaternion turn = Quaternion.FromToRotation(current, direction);
        bone.rotation = Quaternion.Slerp(bone.rotation, turn * bone.rotation, weight);
    }
}
