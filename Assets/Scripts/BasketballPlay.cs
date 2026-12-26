using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
public class BasketballPlay : MonoBehaviour
{
    [SerializeField] private GameRound round;
    [SerializeField] private HoopScoring hoop;
    [SerializeField] private Transform upperGate;
    [SerializeField] private Transform player;
    [SerializeField] private InputActionReference dunkAction;
    [SerializeField] private float possessionSeconds = 24f;
    [SerializeField] private float dunkRange = 1.4f;
    [SerializeField] private UnityEvent<string> possessionDisplayChanged = new();

    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip madeShotClip;
    [SerializeField] private AudioClip missedShotClip;

    private AudioSource musicSource;
    private AudioSource effectsSource;
    private bool shotPending;
    private bool shotCounted;
    private bool resettingBall;
    private Coroutine releaseCheck;
    private Rigidbody ball;
    private XRGrabInteractable grab;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private float shotTime;
    private bool shotClockVisible;
    private Coroutine dunk;
    private Coroutine aimedShot;
    private DesktopPlayer desktop; // Only without a headset

    // A shot taken in time may still land after the clock runs out, but a stuck ball comes back.
    private const float LateShotSeconds = 4f;

    private readonly InputAction controllerDunk = new(
        "Dunk", InputActionType.Button, "<XRController>{RightHand}/{SecondaryButton}");

    private void OnEnable()
    {
        controllerDunk.Enable();
        round.BasketScored += OnBasketScored;
        grab.selectExited.AddListener(OnBallReleased);
    }

    private void OnDisable()
    {
        controllerDunk.Disable();
        round.BasketScored -= OnBasketScored;
        grab.selectExited.RemoveListener(OnBallReleased);
        CancelReleaseCheck();
        shotPending = false;
        musicSource.Stop();
        CancelAimedShot();
    }

    private void OnDestroy() => controllerDunk.Dispose();

    /// <summary>A shot without a headset. The game aims, and about half go in.</summary>
    public void ShootAtHoop()
    {
        CancelAimedShot();
        aimedShot = StartCoroutine(AimAtHoop());
    }

    private IEnumerator AimAtHoop()
    {
        // XR applies its detach velocity in Late Update.
        yield return new WaitForEndOfFrame();
        aimedShot = null;

        if (!round.IsPlaying || grab.isSelected || ball.isKinematic || upperGate == null)
            yield break;

        float gravity = -Physics.gravity.y;
        if (gravity <= 0f)
            yield break;

        Vector3 origin = ball.position;
        Vector3 target = upperGate.position - Vector3.up * 0.15f;
        if (Random.value >= 0.5f)
        {
            Vector3 acrossHoop = Vector3.Cross(Vector3.up, target - origin);
            acrossHoop = acrossHoop.sqrMagnitude > 0.0001f ? acrossHoop.normalized : Vector3.right;
            float missOffset = Random.Range(0.7f, 0.95f);
            target += acrossHoop * (Random.value < 0.5f ? -missOffset : missOffset);
        }
        float apex = Mathf.Max(origin.y, target.y) + 1.5f;
        float rise = Mathf.Sqrt(2f * (apex - origin.y) / gravity);
        float fall = Mathf.Sqrt(2f * (apex - target.y) / gravity);
        float flightTime = rise + fall;
        Vector3 launch = (target - origin - 0.5f * Physics.gravity * flightTime * flightTime)
            / flightTime;

        hoop.ClearPendingBasket();
        ball.linearVelocity = launch;
        MarkShot();
    }

    private void CancelAimedShot()
    {
        if (aimedShot == null)
            return;

        StopCoroutine(aimedShot);
        aimedShot = null;
    }

    private void Awake()
    {
        ball = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.volume = 0.25f;
        musicSource.clip = backgroundMusic;

        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.playOnAwake = false;

        spawnPosition = ball.position;
        spawnRotation = ball.rotation;
        shotTime = possessionSeconds;
    }

    private void Start()
    {
        if (DesktopPlayer.HeadsetFound)
            return;

        desktop = gameObject.AddComponent<DesktopPlayer>();
        desktop.Begin(this, round, grab, player, upperGate);
    }

    private void Update()
    {
        if (!round.IsPlaying)
        {
            if (musicSource.isPlaying)
                musicSource.Stop();

            if (shotClockVisible)
            {
                possessionDisplayChanged.Invoke(string.Empty);
                shotClockVisible = false;
            }
            return;
        }

        if (backgroundMusic != null && !musicSource.isPlaying)
            musicSource.Play();

        shotClockVisible = true;

        if (dunk == null && MadeDunkInput() && CanDunk())
        {
            dunk = StartCoroutine(ReleaseDunk());
            return;
        }

        if (dunk != null)
            return;

        shotTime -= Time.deltaTime;
        possessionDisplayChanged.Invoke(
            Mathf.CeilToInt(Mathf.Max(0f, shotTime)).ToString());

        Vector3 position = ball.position;
        bool outsideCourt = position.y < -1f
            || Mathf.Abs(position.x) > 9f
            || Mathf.Abs(position.z) > 15f;

        bool shotInAir = shotPending && !grab.isSelected && shotTime > -LateShotSeconds;
        if ((shotTime <= 0f && !shotInAir) || outsideCourt)
            ResetBall();
    }

    private void OnBallReleased(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs args)
    {
        if (args.isCanceled || resettingBall || !round.IsPlaying)
            return;

        CancelReleaseCheck();
        releaseCheck = StartCoroutine(CheckShotAfterDetach());
    }

    private IEnumerator CheckShotAfterDetach()
    {
        yield return new WaitForEndOfFrame();
        releaseCheck = null;

        if (!round.IsPlaying || grab.isSelected || dunk != null)
            yield break;

        Vector3 towardRim = upperGate.position - ball.position;
        towardRim.y = 0f;
        Vector3 velocity = ball.linearVelocity;
        if (velocity.y > 0.5f && Vector3.Dot(velocity, towardRim.normalized) > 0.65f)
            MarkShot();
    }

    private void CancelReleaseCheck()
    {
        if (releaseCheck == null)
            return;

        StopCoroutine(releaseCheck);
        releaseCheck = null;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!shotPending || grab.isSelected || ball.position.y > 0.75f)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.65f)
            {
                FinishMissedShot();
                break;
            }
        }
    }

    private void OnBasketScored()
    {
        MarkShot();
        shotPending = false;
        shotTime = possessionSeconds;
        CancelReleaseCheck();
        if (madeShotClip != null)
            effectsSource.PlayOneShot(madeShotClip);
    }

    private void FinishMissedShot()
    {
        if (!shotPending)
            return;

        shotPending = false;
        if (round.IsPlaying && missedShotClip != null)
            effectsSource.PlayOneShot(missedShotClip);
    }

    public void OnBallGrabbed()
    {
        CancelReleaseCheck();
        FinishMissedShot();
        shotCounted = false;
        hoop.ClearPendingBasket();
    }

    private void MarkShot()
    {
        if (!shotCounted)
            round.RecordShot();

        shotCounted = true;
        shotPending = true;
    }

    public void ResetBall()
    {
        if (dunk != null)
        {
            StopCoroutine(dunk);
            dunk = null;
        }

        CancelReleaseCheck();
        FinishMissedShot();
        CancelAimedShot();
        resettingBall = true;
        ReleaseGrip();
        resettingBall = false;
        shotCounted = false;
        hoop.ClearPendingBasket();
        ball.position = spawnPosition;
        ball.rotation = spawnRotation;
        ball.linearVelocity = Vector3.zero;
        ball.angularVelocity = Vector3.zero;
        shotTime = possessionSeconds;
        possessionDisplayChanged.Invoke(Mathf.CeilToInt(shotTime).ToString());
    }

    private bool MadeDunkInput()
    {
        return Keyboard.current?.eKey.wasPressedThisFrame == true
            || (dunkAction?.action ?? controllerDunk).WasPressedThisFrame();
    }

    private bool CanDunk()
    {
        if (!grab.isSelected)
            return false;

        Vector3 offset = player.position - upperGate.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= dunkRange * dunkRange;
    }

    private IEnumerator ReleaseDunk()
    {
        ReleaseGrip();

        // Let XR finish applying its normal release before applying the dunk.
        yield return new WaitForEndOfFrame();

        if (round.IsPlaying && !grab.isSelected)
        {
            hoop.ClearPendingBasket();
            ball.position = upperGate.position + Vector3.up * 0.35f;
            ball.linearVelocity = Vector3.down * 3f;
            MarkShot();
            ball.angularVelocity = Vector3.zero;
        }

        dunk = null;
    }

    private void ReleaseGrip()
    {
        if (desktop != null)
            desktop.LetGo();
        if (grab.isSelected)
            grab.interactionManager.SelectExit(grab.firstInteractorSelecting, grab);
    }
}
