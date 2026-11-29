using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 導演：管理分數、倒數時間、難度階段與遊戲結束
public class GameDirector : MonoBehaviour
{
    [System.Serializable]
    public class Stage
    {
        public float startTime;   // 開始後第幾秒進入此階段
        public float interval;
        public float speed;
        [Range(0f, 1f)] public float bombRate;
    }

    public ItemFactory factory;
    public Text scoreText;
    public Text timerText;
    public Text messageText;

    public float gameTime = 60f;
    public int appleScore = 10;
    public int bombPenalty = 20;

    [Header("關卡設計（依時間遞增難度）")]
    public Stage[] stages =
    {
        new Stage { startTime = 0f,  interval = 1.0f, speed = 2f, bombRate = 0.2f },
        new Stage { startTime = 20f, interval = 0.7f, speed = 3f, bombRate = 0.3f },
        new Stage { startTime = 40f, interval = 0.5f, speed = 4f, bombRate = 0.4f },
    };

    public bool IsGameOver { get; private set; }

    int score;
    float timeLeft;
    float overDuration;
    int stageIndex = -1;

    void Start()
    {
        timeLeft = gameTime;
        messageText.text = "";
        UpdateStage();
        UpdateUI();
    }

    void Update()
    {
        if (IsGameOver)
        {
            // 結束 1.5 秒後點擊可重新開始
            overDuration += Time.deltaTime;
            if (overDuration > 1.5f && Pressed())
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
        UpdateStage();
        UpdateUI();
        if (timeLeft <= 0f) EndGame();
    }

    public void CatchApple()
    {
        score += appleScore;
        UpdateUI();
    }

    public void CatchBomb()
    {
        score = Mathf.Max(0, score - bombPenalty);
        UpdateUI();
    }

    void UpdateStage()
    {
        float elapsed = gameTime - timeLeft;
        while (stageIndex + 1 < stages.Length && elapsed >= stages[stageIndex + 1].startTime)
        {
            Stage s = stages[++stageIndex];
            factory.SetParameters(s.interval, s.speed, s.bombRate);
        }
    }

    void UpdateUI()
    {
        scoreText.text = "Score: " + score;
        timerText.text = "Time: " + Mathf.CeilToInt(timeLeft);
    }

    void EndGame()
    {
        IsGameOver = true;
        factory.enabled = false;
        foreach (FallingItem item in FindObjectsOfType<FallingItem>())
            Destroy(item.gameObject);
        messageText.text = "TIME UP!\nScore: " + score + "\nClick to restart";
    }

    bool Pressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
}
