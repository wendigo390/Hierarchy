using UnityEngine;
using TMPro;
using UnityEngine.UI;

[System.Serializable]
public class VehiclePrice
{
    public string vehicleName;
    public float price = 0f;
}

public class VehicleShopManager : MonoBehaviour
{
    [Header("Referencias")]
    public awakeManager menuManager;
    public vehicleList listOfVehicles;

    [Header("Precios por vehículo")]
    [Tooltip("El orden DEBE coincidir con vehicleList.vehicles[]")]
    public VehiclePrice[] vehiclePrices;

    [Header("UI — Botón de compra")]
    public Button buyButton;
    public TMP_Text buyButtonText;
    public TMP_Text feedbackText;

    [Header("UI — Estado del vehículo")]
    public GameObject selectObject;
    public GameObject blockedObject;

    [Header("UI — Compra exitosa")]
    [Tooltip("Arrastra el objeto CompraR aquí")]
    public GameObject compraRObject;
    [Tooltip("El TMP_Text dentro de CompraR")]
    public TMP_Text compraRText;
    public GameObject compraIObject;
    public TMP_Text compraIText;

    [Header("UI — Nombre del vehículo")]
    [Tooltip("Crea un TMP_Text en el Canvas y arrástralo aquí")]
    public TMP_Text vehicleNameText;

    private const string UNLOCK_PREFIX = "vehicle_unlocked_";
    private int lastPointer = -1;

#if UNITY_EDITOR
    [ContextMenu("Resetear todos los desbloqueos")]
    private void ResetAllUnlocks()
    {
        if (listOfVehicles == null) return;
        for (int i = 0; i < listOfVehicles.vehicles.Length; i++)
            PlayerPrefs.DeleteKey(UNLOCK_PREFIX + i);
        PlayerPrefs.DeleteKey("playerCurrency");
        PlayerPrefs.DeleteKey("pointer");
        PlayerPrefs.Save();
        Debug.Log("[ShopManager] Todo reseteado.");
    }
#endif

    private void Start()
    {
        if (vehiclePrices == null || vehiclePrices.Length == 0)
            AutoFillPrices();

        // CompraR empieza oculto
        if (compraRObject != null) compraRObject.SetActive(false);
        if (compraIObject != null) compraIObject.SetActive(false);

        StartCoroutine(DelayedRefresh());
    }

    private System.Collections.IEnumerator DelayedRefresh()
    {
        yield return null;
        RefreshBuyButton();
    }

    private void Update()
    {
        if (menuManager == null) return;
        if (menuManager.vehiclePointer != lastPointer)
        {
            lastPointer = menuManager.vehiclePointer;
            RefreshBuyButton();
        }
    }

    public void RefreshBuyButton()
    {
        if (menuManager == null) return;

        int index = menuManager.vehiclePointer;
        bool unlocked = IsUnlocked(index);
        float price = GetPrice(index);

        //Select / Blocked 
        if (selectObject != null) selectObject.SetActive(unlocked);
        if (blockedObject != null) blockedObject.SetActive(!unlocked);

        //  Nombre del vehículo 
        RefreshVehicleName(index);

        //  Botón de compra 
        if (buyButton == null) return;

        if (unlocked || price <= 0f)
        {
            buyButton.gameObject.SetActive(false);
        }
        else
        {
            buyButton.gameObject.SetActive(true);
            buyButton.interactable = true;

            ColorBlock cb = buyButton.colors;
            cb.normalColor = Color.red;
            cb.highlightedColor = new Color(1f, 0.4f, 0.4f);
            cb.pressedColor = new Color(0.7f, 0f, 0f);
            buyButton.colors = cb;

            if (buyButtonText != null)
                buyButtonText.text = $"Buy ${price:###,###,##0}";
        }
    }

    public void OnBuyButtonPressed()
    {
        if (menuManager == null) return;

        int index = menuManager.vehiclePointer;
        float price = GetPrice(index);

        if (IsUnlocked(index)) return;

        if (CurrencyManager.Instance != null && CurrencyManager.Instance.SpendCurrency(price))
        {
            PlayerPrefs.SetInt(UNLOCK_PREFIX + index, 1);
            PlayerPrefs.Save();

            ShowCompraR("Purchase successful!");
            RefreshBuyButton();
        }
        else
        {
            ShowCompraI("Insufficient funds.");
            ShowFeedback("Insufficient funds.");
        }
    }

    // Nombre del vehículo

    private void RefreshVehicleName(int index)
    {
        if (vehicleNameText == null) return;

        if (vehiclePrices != null && index < vehiclePrices.Length
            && !string.IsNullOrEmpty(vehiclePrices[index].vehicleName))
        {
            vehicleNameText.text = vehiclePrices[index].vehicleName;
        }
        else if (listOfVehicles != null && index < listOfVehicles.vehicles.Length
                 && listOfVehicles.vehicles[index] != null)
        {
            vehicleNameText.text = listOfVehicles.vehicles[index].name;
        }
        else
        {
            vehicleNameText.text = "";
        }
    }

    //  Mensaje de compra exitosa 

    private void ShowCompraR(string msg)
    {
        if (compraRObject == null) return;

        if (compraRText != null) compraRText.text = msg;
        compraRObject.SetActive(true);

        CancelInvoke(nameof(HideCompraR));
        Invoke(nameof(HideCompraR), 2.5f);
    }

    private void HideCompraR()
    {
        if (compraRObject != null) compraRObject.SetActive(false);
    }


    private void ShowCompraI(string msg)
    {
        if (compraIObject == null) return;

        if (compraIText != null) compraIText.text = msg;
        compraIObject.SetActive(true);

        CancelInvoke(nameof(HideCompraI));
        Invoke(nameof(HideCompraI), 2.5f);
    }

    private void HideCompraI()
    {
        if (compraIObject != null)
            compraIObject.SetActive(false);
    }

    //  Feedback de error 

    private void ShowFeedback(string msg)
    {
        if (feedbackText == null) return;
        feedbackText.text = msg;
        CancelInvoke(nameof(ClearFeedback));
        Invoke(nameof(ClearFeedback), 2.5f);
    }

    private void ClearFeedback() { if (feedbackText != null) feedbackText.text = ""; }

    //  Helpers

    public bool IsUnlocked(int index)
    {
        if (GetPrice(index) <= 0f) return true;
        return PlayerPrefs.GetInt(UNLOCK_PREFIX + index, 0) == 1;
    }

    public float GetPrice(int index)
    {
        if (vehiclePrices == null || index >= vehiclePrices.Length) return 0f;
        return vehiclePrices[index].price;
    }

    private void AutoFillPrices()
    {
        if (listOfVehicles == null) return;
        vehiclePrices = new VehiclePrice[listOfVehicles.vehicles.Length];
        for (int i = 0; i < listOfVehicles.vehicles.Length; i++)
        {
            vehiclePrices[i] = new VehiclePrice
            {
                vehicleName = listOfVehicles.vehicles[i] != null
                    ? listOfVehicles.vehicles[i].name : "Vehículo " + i,
                price = i == 0 ? 0f : 500f * i
            };
        }
    }
}