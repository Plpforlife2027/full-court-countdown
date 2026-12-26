using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Management;

/// <summary>
/// Lets you play with a keyboard and mouse when there is no headset. It takes
/// over the VR rig: the camera becomes your head, and one hand carries the ball.
/// </summary>
public sealed class DesktopPlayer : MonoBehaviour
{
    private const float WalkSpeed = 3.5f, Turn = 0.1f, EyeHeight = 1.65f, Reach = 2.75f;

    // Where the ball is carried, seen from your eyes. The defender jumps when it goes up.
    private static readonly Vector3 CarryLow = new(0.2f, -0.42f, 0.85f);
    private static readonly Vector3 CarryHigh = new(0.5f, 0f, 0.85f); // To the side, so you still see the hoop
    // Compared to your eyes: below the first the defender relaxes, above the second it jumps.
    private const float LowEnough = -0.38f, HighEnough = -0.05f;

    private const string Key = "<color=#FFB04F>";
    private const string Controls =
        Key + "WASD</color>  WALK\n" + Key + "MOUSE</color>  LOOK\n"
        + Key + "HOLD LEFT BUTTON</color>  PICK UP THE BALL\n" + Key + "LET GO</color>  SHOOT AT THE HOOP\n"
        + Key + "HOLD RIGHT BUTTON</color>  FAKE A SHOT\n" + Key + "E</color>  DUNK, CLOSE TO THE HOOP";

    private static bool introduced; // The controls open by themselves only before the first round.

    private BasketballPlay play;
    private GameRound round;
    private XRGrabInteractable ball;
    private Transform head, rig, hoop;
    private CharacterController body;
    private DesktopHand hand;
    private GameObject panel;
    private TMP_Text panelText;
    private float yaw, pitch, raised;
    private bool wantsBall, shooting, paused;

    public static bool HeadsetFound
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return true;
#else
            XRGeneralSettings settings = XRGeneralSettings.Instance;
            return settings != null && settings.Manager != null && settings.Manager.activeLoader != null;
#endif
        }
    }

    public void Begin(BasketballPlay play, GameRound round, XRGrabInteractable ball, Transform head, Transform hoop)
    {
        (this.play, this.round, this.ball, this.head, this.hoop) = (play, round, ball, head, hoop);
        TakeOverRig();
        CreateHand();
        CreatePanel();
        SetPaused(!introduced);
        introduced = true;
    }

    private void TakeOverRig()
    {
        Transform offset = head.parent;
        rig = offset.parent;
        foreach (Transform part in offset)
            if (part != head)
                part.gameObject.SetActive(false); // The VR hands
        foreach (Transform part in rig)
            if (part != offset)
                part.gameObject.SetActive(false); // Walking and turning with thumbsticks
        foreach (MonoBehaviour script in rig.GetComponents<MonoBehaviour>())
            script.enabled = false;
        if (head.TryGetComponent(out TrackedPoseDriver tracking))
            tracking.enabled = false;

        offset.localPosition = Vector3.zero;
        head.localPosition = Vector3.up * EyeHeight;
        head.GetComponent<Camera>().fieldOfView = 70f;
        yaw = rig.eulerAngles.y;

        body = rig.GetComponent<CharacterController>();
        body.enabled = true;
        body.height = 1.75f;
        body.center = Vector3.up * 0.9f;
        foreach (Collider part in ball.colliders)
            Physics.IgnoreCollision(body, part);
    }

    private void CreateHand()
    {
        ball.useDynamicAttach = false; // Carry the ball in front, not where it was picked up.
        hand = new GameObject("Desktop Hand").AddComponent<DesktopHand>();
        hand.transform.SetParent(rig, false);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keyboard == null || mouse == null)
            return;

        if (paused)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
                Application.Quit();
            else if (mouse.leftButton.wasPressedThisFrame)
                SetPaused(false);
            return;
        }
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            SetPaused(true);
            return;
        }

        Look(mouse.delta.ReadValue() * Turn);
        Walk(keyboard);
        MoveHand(shooting || mouse.rightButton.isPressed);

        if (!round.IsPlaying || !hand.isPerformingManualInteraction)
            shooting = false;
        if (!round.IsPlaying)
        {
            LetGo();
            return;
        }
        if (shooting)
        {
            // Lift the ball first, or it hits the defender's chest.
            if (raised < 1f)
                return;
            shooting = false;
            LetGo();
            play.ShootAtHoop();
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame)
            wantsBall = true;
        if (mouse.leftButton.isPressed)
        {
            if (wantsBall && !ball.isSelected && (ball.transform.position - head.position).magnitude < Reach)
                hand.StartManualInteraction((IXRSelectInteractable)ball);
            if (hand.isPerformingManualInteraction)
                wantsBall = false; // After a shot or a dunk, press again to pick it up.
        }
        else
        {
            wantsBall = false;
            if (!hand.isPerformingManualInteraction)
                return;
            if (IsFacingHoop())
                shooting = true;
            else
                LetGo();
        }
    }

    private void Look(Vector2 turn)
    {
        yaw += turn.x;
        pitch = Mathf.Clamp(pitch - turn.y, -80f, 80f);
        rig.rotation = Quaternion.Euler(0f, yaw, 0f);
        head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Walk(Keyboard keyboard)
    {
        var step = new Vector3(
            keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue(), 0f,
            keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue());
        body.Move((rig.rotation * Vector3.ClampMagnitude(step, 1f) * WalkSpeed + Vector3.down * 2f) * Time.deltaTime);

        Vector3 position = rig.position;
        rig.position = new Vector3(Mathf.Clamp(position.x, -8.5f, 8.5f), position.y, Mathf.Clamp(position.z, -14.5f, 14.5f));
    }

    private void MoveHand(bool raise)
    {
        raised = Mathf.MoveTowards(raised, raise ? 1f : 0f, Time.deltaTime * 7f);
        // The ball follows your eyes, so you can see it, but it stays low until you raise it.
        Vector3 low = head.TransformPoint(CarryLow);
        low.y = Mathf.Clamp(low.y, head.position.y - 1.2f, head.position.y + LowEnough);
        Vector3 high = head.TransformPoint(CarryHigh);
        high.y = Mathf.Max(high.y, head.position.y + HighEnough);
        hand.transform.position = Vector3.Lerp(low, high, raised);
        hand.transform.rotation = rig.rotation;
    }

    private bool IsFacingHoop()
    {
        Vector3 toHoop = hoop.position - head.position;
        toHoop.y = 0f;
        return Vector3.Dot(toHoop.normalized, rig.forward) > 0.35f;
    }

    public void LetGo()
    {
        if (hand != null && hand.isPerformingManualInteraction)
            hand.EndManualInteraction();
    }

    // ---------- The controls, shown before the first round and with Esc ----------

    private void SetPaused(bool pause)
    {
        paused = pause;
        panelText.text = (introduced ? "PAUSED" : "FULL COURT COUNTDOWN") + "\n\n<size=60%>"
            + $"SCORE {round.PointsToWin} POINTS BEFORE TIME RUNS OUT\n\n{Controls}\n\n"
            + Key + "CLICK</color>  PLAY\n" + Key + "ESC</color>  QUIT</size>";
        panel.SetActive(pause);
        Time.timeScale = pause ? 0f : 1f;
        AudioListener.pause = pause;
        Cursor.lockState = pause ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = pause;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && panel != null)
            SetPaused(true);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void CreatePanel()
    {
        TMP_FontAsset font = FindAnyObjectByType<TextMeshProUGUI>().font; // The scoreboard's

        panel = new GameObject("Controls", typeof(Canvas), typeof(CanvasScaler));
        panel.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = panel.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        AddToPanel<Image>("Shade").color = new Color(0.03f, 0.02f, 0.06f, 0.94f);
        panelText = AddToPanel<TextMeshProUGUI>("Text");
        panelText.font = font;
        panelText.fontSize = 70f;
        panelText.color = new Color(1f, 0.91f, 0.65f);
        panelText.alignment = TextAlignmentOptions.Center;
    }

    private T AddToPanel<T>(string name) where T : Graphic
    {
        var graphic = new GameObject(name).AddComponent<T>();
        graphic.rectTransform.SetParent(panel.transform, false);
        graphic.rectTransform.anchorMin = Vector2.zero;
        graphic.rectTransform.anchorMax = Vector2.one;
        graphic.rectTransform.offsetMin = graphic.rectTransform.offsetMax = Vector2.zero;
        return graphic;
    }
}
