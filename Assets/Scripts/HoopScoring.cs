using UnityEngine;

public class HoopScoring : MonoBehaviour
{
    [SerializeField] private Rigidbody playableBall;
    [SerializeField] private GameRound round;
    [SerializeField] private float maxGateInterval = 0.75f;

    private float armedUntil = -1f;
    private bool cameFromBelow; // Not a basket, even if the ball falls back through.

    public void EnterGate(Rigidbody enteringBall, bool isUpperGate)
    {
        if (!round.IsPlaying || enteringBall != playableBall)
            return;

        if (enteringBall.linearVelocity.y >= 0f)
        {
            armedUntil = -1f;
            cameFromBelow |= !isUpperGate;
            return;
        }

        if (isUpperGate)
        {
            armedUntil = Time.time + maxGateInterval;
            return;
        }

        bool madeBasket = !cameFromBelow && Time.time <= armedUntil;
        armedUntil = -1f;

        if (madeBasket)
        {
            round.AddBasket();
            Debug.Log("Basket scored: +2");
        }
    }

    /// <summary>Starts fresh. Called when the ball is grabbed, dunked or put back.</summary>
    public void ClearPendingBasket()
    {
        armedUntil = -1f;
        cameFromBelow = false;
    }
}