using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls a single slot reel's scrolling animation, wrapping, and landing alignment.
/// </summary>
public class ReelController : MonoBehaviour
{
    [Header("Reel Setup")]
    [SerializeField] private Image[] slotImages; // Assign the 4 child Images
    [SerializeField] private float symbolSpacing = 200f;
    [SerializeField] private float spinSpeed = 1800f;
    [SerializeField] private float stopBounceDuration = 0.35f;

    public bool IsSpinning { get; private set; }
    private SymbolData[] _availableSymbols;

    /// <summary>
    /// Initializes the reel with random starting symbols aligned to the center.
    /// </summary>
    public void Initialize(SymbolData[] symbols)
    {
        _availableSymbols = symbols;
        ResetSlotPositions();
        for (int i = 0; i < slotImages.Length; i++)
        {
            slotImages[i].sprite = GetRandomSprite();
        }
    }

    /// <summary>
    /// Starts spinning the reel and lands cleanly on the predetermined target symbol.
    /// </summary>
    public void StartSpin(SymbolData targetSymbol, float spinDuration, Action onReelStopped)
    {
        if (IsSpinning) return;
        StartCoroutine(SpinRoutine(targetSymbol, spinDuration, onReelStopped));
    }

    private IEnumerator SpinRoutine(SymbolData targetSymbol, float duration, Action onReelStopped)
    {
        IsSpinning = true;
        float elapsed = 0f;
        float bottomLimit = -symbolSpacing * 1.5f;
        float totalStripHeight = symbolSpacing * slotImages.Length;

        // Phase 1: Continuous fast downward scroll with seamless wrapping
        while (elapsed < duration)
        {
            float step = spinSpeed * Time.deltaTime;
            for (int i = 0; i < slotImages.Length; i++)
            {
                RectTransform rt = slotImages[i].rectTransform;
                Vector2 pos = rt.anchoredPosition;
                pos.y -= step;

                if (pos.y < bottomLimit)
                {
                    pos.y += totalStripHeight;
                    slotImages[i].sprite = GetRandomSprite();
                }

                rt.anchoredPosition = pos;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // Phase 2: Stage the target symbol just above center and ease into Y = 0 with mechanical bounce
        Vector2[] startPositions = new Vector2[slotImages.Length];
        Vector2[] endPositions = new Vector2[slotImages.Length];

        for (int i = 0; i < slotImages.Length; i++)
        {
            // Slot 0 will be our target symbol landing at Y = 0
            float endY = (i == 0) ? 0f : (i == 1 ? symbolSpacing : (i == 2 ? -symbolSpacing : symbolSpacing * 2f));
            float startY = endY + symbolSpacing;

            startPositions[i] = new Vector2(0f, startY);
            endPositions[i] = new Vector2(0f, endY);
            slotImages[i].rectTransform.anchoredPosition = startPositions[i];
            slotImages[i].sprite = (i == 0) ? targetSymbol.icon : GetRandomSprite();
        }

        float stopTimer = 0f;
        while (stopTimer < stopBounceDuration)
        {
            stopTimer += Time.deltaTime;
            float t = Mathf.Clamp01(stopTimer / stopBounceDuration);
            float easedT = EaseOutBack(t);

            for (int i = 0; i < slotImages.Length; i++)
            {
                slotImages[i].rectTransform.anchoredPosition =
                    Vector2.LerpUnclamped(startPositions[i], endPositions[i], easedT);
            }
            yield return null;
        }

        // Guarantee pixel-perfect final alignment
        for (int i = 0; i < slotImages.Length; i++)
        {
            slotImages[i].rectTransform.anchoredPosition = endPositions[i];
        }

        IsSpinning = false;
        onReelStopped?.Invoke();
    }

    private void ResetSlotPositions()
    {
        for (int i = 0; i < slotImages.Length; i++)
        {
            float y = (i == 0) ? 0f : (i == 1 ? symbolSpacing : (i == 2 ? -symbolSpacing : symbolSpacing * 2f));
            slotImages[i].rectTransform.anchoredPosition = new Vector2(0f, y);
        }
    }

    private Sprite GetRandomSprite()
    {
        int idx = UnityEngine.Random.Range(0, _availableSymbols.Length);
        return _availableSymbols[idx].icon;
    }

    // Standard EaseOutBack curve for a realistic slot machine overshoot-and-settle feel
    private float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}