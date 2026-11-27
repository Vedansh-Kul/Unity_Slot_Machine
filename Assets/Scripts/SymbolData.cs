using UnityEngine;

/// <summary>
/// Represents a single slot symbol's configuration and payout value.
/// </summary>
[System.Serializable]
public class SymbolData
{
    public string symbolName;
    public Sprite icon;
    [Tooltip("Payout multiplier when all 3 reels match this symbol.")]
    public int payoutMultiplier = 5;
    [Tooltip("Optional bonus: counts as a match with any other symbol.")]
    public bool isWild = false;
}