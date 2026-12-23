using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Base")]
    [SerializeField] private int baseHealth = 20;
    [SerializeField] private int startingGold = 150;

    public int BaseHealth { get; private set; }
    public int Gold { get; private set; }
    public bool IsGameOver { get; private set; }

    public event System.Action<int> OnHealthChanged;
    public event System.Action<int> OnGoldChanged;
    public event System.Action OnGameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BaseHealth = baseHealth;
        Gold = startingGold;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(BaseHealth);
        OnGoldChanged?.Invoke(Gold);
    }

    public bool SpendGold(int amount)
    {
        if (IsGameOver || amount < 0 || Gold < amount) return false;
        Gold -= amount;
        OnGoldChanged?.Invoke(Gold);
        return true;
    }

    public void AddGold(int amount)
    {
        if (IsGameOver || amount <= 0) return;
        Gold += amount;
        OnGoldChanged?.Invoke(Gold);
    }

    public void DamageBase(int damage)
    {
        if (IsGameOver || damage <= 0) return;
        BaseHealth = Mathf.Max(0, BaseHealth - damage);
        OnHealthChanged?.Invoke(BaseHealth);
        if (BaseHealth == 0)
        {
            IsGameOver = true;
            OnGameOver?.Invoke();
        }
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
