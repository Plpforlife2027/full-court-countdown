using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class RoundScreens : MonoBehaviour
{
    [SerializeField] private string nextScene;
    [SerializeField] private TMP_Text resultLabel;
    [SerializeField, Min(0f)] private float returnDelaySeconds = 5f;

    private static int finalScore;
    private static int finalBaskets;
    private static int finalAttempts;
    private bool loading;
    private void Start()
    {
        if (resultLabel != null)
        {
            float percentage = finalAttempts == 0 ? 0f : (float)finalBaskets / finalAttempts;
            resultLabel.alignment = TextAlignmentOptions.Center;
            resultLabel.text = $"<size=70%>{resultLabel.text.Trim()}</size>\n"
                + $"<size=42%>FINAL SCORE  {finalScore}\nBASKETS MADE  {finalBaskets}\nSHOTS TAKEN  {finalAttempts}\n"
                + $"SHOOTING  {percentage:P0}</size>\n"
                + $"<size=38%>RETURNING TO THE COURT IN {Mathf.CeilToInt(returnDelaySeconds)} SECONDS</size>";
        }

        StartCoroutine(ReturnToCourt());
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            Application.Quit();
    }

    private System.Collections.IEnumerator ReturnToCourt()
    {
        yield return new WaitForSeconds(returnDelaySeconds);

        if (loading)
            yield break;

        loading = true;
        SceneManager.LoadSceneAsync(nextScene);
    }

    public static void LoadResult(bool won, int score, int baskets, int attempts)
    {
        finalScore = score;
        finalBaskets = baskets;
        finalAttempts = attempts;
        SceneManager.LoadSceneAsync(won ? "WinScreen" : "LoseScreen");
    }
}
