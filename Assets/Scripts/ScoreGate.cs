using UnityEngine;

public class ScoreGate : MonoBehaviour
{
    [SerializeField] private HoopScoring hoop;
    [SerializeField] private bool isUpperGate;

    private void OnTriggerEnter(Collider other) => Report(other);

    // A ball that rattles on the rim can turn downwards while it is already inside
    // the upper gate, so that gate keeps watching it.
    private void OnTriggerStay(Collider other)
    {
        if (isUpperGate)
            Report(other);
    }

    private void Report(Collider other)
    {
        Rigidbody ball = other.attachedRigidbody;

        if (ball != null)
            hoop.EnterGate(ball, isUpperGate);
    }
}