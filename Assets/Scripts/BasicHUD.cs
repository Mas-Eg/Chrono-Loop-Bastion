using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BasicHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private GameObject gameOverPanel;

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGoldChanged += UpdateGold;
            GameManager.Instance.OnHealthChanged += UpdateHealth;
            GameManager.Instance.OnGameOver += ShowGameOver;
            UpdateGold(GameManager.Instance.Gold);
            UpdateHealth(GameManager.Instance.BaseHealth);
        }

        EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
        if (spawner != null)
        {
            spawner.OnWaveChanged += UpdateWave;
            UpdateWave(spawner.CurrentWave);
        }
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnGoldChanged -= UpdateGold;
        GameManager.Instance.OnHealthChanged -= UpdateHealth;
        GameManager.Instance.OnGameOver -= ShowGameOver;
    }

    private void UpdateGold(int value) { if (goldText != null) goldText.text = $"Gold: {value}"; }
    private void UpdateHealth(int value) { if (healthText != null) healthText.text = $"Base: {value}"; }
    private void UpdateWave(int value) { if (waveText != null) waveText.text = $"Wave: {value}"; }
    private void ShowGameOver() { if (gameOverPanel != null) gameOverPanel.SetActive(true); }

    public void RestartGame()
    {
        if (GameManager.Instance != null) GameManager.Instance.Restart();
    }
}
