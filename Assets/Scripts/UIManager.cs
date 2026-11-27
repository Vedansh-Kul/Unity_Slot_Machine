using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Handles all HUD text updates, button states, keyboard shortcuts, lever object toggling, and popup dialogs.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SlotMachineManager slotManager;
    [SerializeField] private TMP_Text balanceText;
    [SerializeField] private TMP_Text betText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button spinButton;
    [SerializeField] private Button betUpButton;
    [SerializeField] private Button betDownButton;

    [Header("Lever / Slider Visuals")]
    [SerializeField] private GameObject leverNormalObject;
    [SerializeField] private GameObject leverPressedObject;
    [SerializeField] private float leverPullDuration = 0.25f;

    [Header("Refill Popup")]
    [SerializeField] private GameObject refillPopup;
    [SerializeField] private Button yesRefillButton;
    [SerializeField] private Button noRefillButton;

    private void OnEnable()
    {
        slotManager.OnStateUpdated += UpdateHUD;
        slotManager.OnSpinStateChanged += HandleSpinStateChanged;
        slotManager.OnOutOfCredits += ShowRefillPopup;
    }

    private void OnDisable()
    {
        slotManager.OnStateUpdated -= UpdateHUD;
        slotManager.OnSpinStateChanged -= HandleSpinStateChanged;
        slotManager.OnOutOfCredits -= ShowRefillPopup;
    }

    private void Start()
    {
        spinButton.onClick.AddListener(slotManager.Spin);
        if (betUpButton != null) betUpButton.onClick.AddListener(() => slotManager.ChangeBet(10));
        if (betDownButton != null) betDownButton.onClick.AddListener(() => slotManager.ChangeBet(-10));

        if (yesRefillButton != null)
        {
            yesRefillButton.onClick.AddListener(() =>
            {
                slotManager.RefillBalance(500);
                refillPopup.SetActive(false);
            });
        }

        if (noRefillButton != null)
        {
            noRefillButton.onClick.AddListener(() => refillPopup.SetActive(false));
        }

        if (refillPopup != null) refillPopup.SetActive(false);

        // Start with the normal lever visible and the pressed lever hidden
        if (leverNormalObject != null) leverNormalObject.SetActive(true);
        if (leverPressedObject != null) leverPressedObject.SetActive(false);
    }

    private void Update()
    {
        bool popupOpen = refillPopup != null && refillPopup.activeSelf;
        if (!popupOpen && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            slotManager.Spin();
        }
    }

    private void UpdateHUD(int balance, int bet, int winAmount, string message)
    {
        balanceText.text = $"Balance: {balance}";
        betText.text = $"Bet: {bet}";
        statusText.text = message;
    }

    private void HandleSpinStateChanged(bool isSpinning)
    {
        spinButton.interactable = !isSpinning;
        if (betUpButton != null) betUpButton.interactable = !isSpinning;
        if (betDownButton != null) betDownButton.interactable = !isSpinning;

        if (isSpinning && leverNormalObject != null && leverPressedObject != null)
        {
            StartCoroutine(PullLeverRoutine());
        }
    }

    private IEnumerator PullLeverRoutine()
    {
        leverNormalObject.SetActive(false);
        leverPressedObject.SetActive(true);

        yield return new WaitForSeconds(leverPullDuration);

        leverPressedObject.SetActive(false);
        leverNormalObject.SetActive(true);
    }

    private void ShowRefillPopup()
    {
        if (refillPopup != null) refillPopup.SetActive(true);
    }
}