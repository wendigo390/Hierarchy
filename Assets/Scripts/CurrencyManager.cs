using UnityEngine;
using TMPro;

public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    [Header("UI - Texto del saldo")]
    public TMP_Text balanceTextMenu;     // Arrastra aquí el objeto "totalmoney" del menú
    public TMP_Text balanceTextHUD;      // Déjalo vacío, no quieres mostrarlo en carrera

    [Header("Configuración")]
    [Tooltip("Cuántos puntos de drift = 1 moneda")]
    public float pointsPerCoin = 100f;

    private const string CURRENCY_KEY = "playerCurrency";
    private float balance;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadCurrency();
    }

    public void AddFromDriftScore(float driftPoints)
    {
        float earned = Mathf.Floor(driftPoints / pointsPerCoin);
        if (earned <= 0)
        {
            Debug.Log($"[CurrencyManager] Score {driftPoints} insuficiente (mínimo {pointsPerCoin} pts).");
            return;
        }
        balance += earned;
        SaveCurrency();
        RefreshUI();
        Debug.Log($"[CurrencyManager] +{earned} monedas. Saldo: {balance}");
    }

    public bool SpendCurrency(float amount)
    {
        if (balance < amount)
        {
            Debug.Log($"[CurrencyManager] Saldo insuficiente. Tienes {balance}, necesitas {amount}.");
            return false;
        }
        balance -= amount;
        SaveCurrency();
        RefreshUI();
        return true;
    }



    public float GetBalance() => balance;

    private void SaveCurrency()
    {
        PlayerPrefs.SetFloat(CURRENCY_KEY, balance);
        PlayerPrefs.Save();
    }

    private void LoadCurrency()
    {
        balance = PlayerPrefs.GetFloat(CURRENCY_KEY, 100f);  //  cambia 0f por 100f
        RefreshUI();
    }

    public void RefreshUI()
    {
        string display = "$" + balance.ToString("###,###,##0");
        if (balanceTextMenu != null) balanceTextMenu.text = display;
        if (balanceTextHUD != null) balanceTextHUD.text = display;
    }
}