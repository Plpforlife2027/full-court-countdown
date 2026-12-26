using UnityEngine;
using UnityEngine.Events;

public class GameRound : MonoBehaviour
{
    private enum RoundState { Playing, Won, Lost }

    [SerializeField] private float roundSeconds = 120f;
    [SerializeField] private int pointsToWin = 6;
    [SerializeField] private UnityEvent<string> displayChanged = new();
    [SerializeField] private UnityEvent<string> clockDisplayChanged = new();
    [SerializeField] private UnityEvent roundStarted = new();

    private RoundState state;
    private float timeLeft;
    private int score;
    private int basketsMade;
    private int shotsTaken;

    public bool IsPlaying => state == RoundState.Playing;
    public int PointsToWin => pointsToWin;
    public event System.Action BasketScored;

    private void Start()
    {
        BeginRound();
    }

    private void Update()
    {
        if (!IsPlaying)
            return;

        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);

        if (timeLeft <= 0f)
        {
            state = score >= pointsToWin ? RoundState.Won : RoundState.Lost;
            RoundScreens.LoadResult(state == RoundState.Won, score, basketsMade, shotsTaken);
        }

        UpdateDisplay();
    }

    public void BeginRound()
    {
        score = 0;
        basketsMade = 0;
        shotsTaken = 0;
        timeLeft = roundSeconds;
        state = RoundState.Playing;
        roundStarted.Invoke();
        UpdateDisplay();
    }

    public void AddBasket()
    {
        if (!IsPlaying)
            return;

        score += 2;
        basketsMade++;
        BasketScored?.Invoke();
        UpdateDisplay();
    }

    public void RecordShot()
    {
        if (IsPlaying)
            shotsTaken++;
    }

    private void UpdateDisplay()
    {
        int seconds = Mathf.CeilToInt(timeLeft);
        string clock = $"{seconds / 60:00}:{seconds % 60:00}";

        string message = state switch
        {
            RoundState.Won => $"YOU WIN!\nScore: {score}",
            RoundState.Lost => $"TIME'S UP\nScore: {score}/{pointsToWin}",
            _ => $"<align=left>SCORE {score}/{pointsToWin}</align>"
        };

        displayChanged.Invoke(message);
        clockDisplayChanged.Invoke(IsPlaying ? clock : string.Empty);
    }
}
