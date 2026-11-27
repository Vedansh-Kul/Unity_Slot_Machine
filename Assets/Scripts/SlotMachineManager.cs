using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Core game controller managing RNG outcomes, credits, bet logic, tiered payouts,
/// and Dynamic RTP (House Edge) balancing with randomized peak and recovery floor.
/// </summary>
public class SlotMachineManager : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private SymbolData[] symbols;
    [SerializeField] private ReelController[] reels;
    [SerializeField] private int startingBalance = 1000;
    [SerializeField] private int currentBet = 50;
    [SerializeField] private int minBet = 10;
    [SerializeField] private int maxBet = 200;

    [Header("Payout Rules")]
    [SerializeField] private int maxJackpotMultiplier = 3;
    [SerializeField] private float premiumPairMultiplier = 2.0f;
    [SerializeField] private float standardPairMultiplier = 1.5f;
    [SerializeField] private float mysteryBonusMultiplier = 1.5f;
    [Range(0f, 1f)]
    [SerializeField] private float mysteryBonusChance = 0.15f;

    [Header("Dynamic RTP / House Edge")]
    [Tooltip("Tightens odds after passing 2x+ starting balance until balance falls below starting balance.")]
    [SerializeField] private bool enableDynamicHouseEdge = true;
    [SerializeField] private float minPeakMultiplier = 2.0f;      // e.g., 2000
    [SerializeField] private float maxPeakMultiplier = 2.3f;      // e.g., 2300
    [SerializeField] private float recoveryFloorMultiplier = 0.45f; // Drops to ~450 before resetting
    [Range(0f, 1f)]
    [SerializeField] private float houseEdgeLossChance = 0.80f;   // 80% chance to draw all-different symbols

    [Header("Timing")]
    [SerializeField] private float baseSpinDuration = 1.2f;
    [SerializeField] private float reelStopDelay = 0.45f;

    public event Action<int, int, int, string> OnStateUpdated; // balance, bet, lastWin, statusMessage
    public event Action<bool> OnSpinStateChanged;
    public event Action OnOutOfCredits;

    private int _balance;
    private int _reelsStoppedCount;
    private SymbolData[] _currentResult;
    private bool _isSpinning;
    private bool _isHouseEdgeActive;
    private int _currentPeakTarget;
    private int _currentRecoveryFloor;
    private System.Random _rng;

    private void Start()
    {
        // Use System.Random seeded with Guid hash for unpredictable RNG
        _rng = new System.Random(Guid.NewGuid().GetHashCode());
        _balance = startingBalance;
        _currentResult = new SymbolData[reels.Length];

        RollNewDynamicThresholds(startingBalance);

        // Safety net: ensure valid names and cap jackpot multipliers at maxJackpotMultiplier (3x)
        for (int i = 0; i < symbols.Length; i++)
        {
            if (symbols[i].payoutMultiplier <= 0)
            {
                symbols[i].payoutMultiplier = maxJackpotMultiplier;
            }
            else
            {
                symbols[i].payoutMultiplier = Mathf.Min(symbols[i].payoutMultiplier, maxJackpotMultiplier);
            }

            if (string.IsNullOrWhiteSpace(symbols[i].symbolName))
            {
                symbols[i].symbolName = symbols[i].icon != null ? symbols[i].icon.name : $"Symbol {i + 1}";
            }
        }

        foreach (ReelController reel in reels)
        {
            reel.Initialize(symbols);
        }

        OnStateUpdated?.Invoke(_balance, currentBet, 0, "Press SPIN to play!");
    }

    public void Spin()
    {
        if (_isSpinning) return;

        if (_balance < currentBet)
        {
            OnOutOfCredits?.Invoke();
            return;
        }

        UpdateHouseEdgeState();

        _isSpinning = true;
        _balance -= currentBet;
        _reelsStoppedCount = 0;

        OnSpinStateChanged?.Invoke(true);
        OnStateUpdated?.Invoke(_balance, currentBet, 0, "Spinning...");

        GenerateSpinOutcomes();

        for (int i = 0; i < reels.Length; i++)
        {
            float duration = baseSpinDuration + (i * reelStopDelay);
            reels[i].StartSpin(_currentResult[i], duration, HandleReelStopped);
        }
    }

    /// <summary>
    /// Sets a randomized peak (2.0x - 2.3x baseline) and a recovery floor (0.45x baseline).
    /// </summary>
    private void RollNewDynamicThresholds(int baselineBalance)
    {
        double randomFactor = minPeakMultiplier + (_rng.NextDouble() * (maxPeakMultiplier - minPeakMultiplier));
        _currentPeakTarget = Mathf.RoundToInt((float)(baselineBalance * randomFactor));
        _currentRecoveryFloor = Mathf.RoundToInt(baselineBalance * recoveryFloorMultiplier);
    }

    /// <summary>
    /// Activates cool-down once balance passes the randomized 2x+ peak;
    /// stays active until balance drops well below starting balance (recovery floor).
    /// </summary>
    private void UpdateHouseEdgeState()
    {
        if (!enableDynamicHouseEdge)
        {
            _isHouseEdgeActive = false;
            return;
        }

        if (!_isHouseEdgeActive && _balance >= _currentPeakTarget)
        {
            _isHouseEdgeActive = true;
        }
        else if (_isHouseEdgeActive && _balance <= _currentRecoveryFloor)
        {
            _isHouseEdgeActive = false;
            // Re-roll next peak relative to original starting balance so the cycle can repeat
            RollNewDynamicThresholds(startingBalance);
        }
    }

    private void GenerateSpinOutcomes()
    {
        bool forceDistinctLoss = _isHouseEdgeActive
                                 && symbols.Length >= reels.Length
                                 && _rng.NextDouble() < houseEdgeLossChance;

        if (forceDistinctLoss)
        {
            // Pick unique random symbols so all reels land differently
            List<SymbolData> pool = new List<SymbolData>(symbols);
            for (int i = 0; i < reels.Length; i++)
            {
                int pickIndex = _rng.Next(0, pool.Count);
                _currentResult[i] = pool[pickIndex];
                pool.RemoveAt(pickIndex);
            }
            return;
        }

        // Standard independent RNG per reel
        for (int i = 0; i < reels.Length; i++)
        {
            int randomIndex = _rng.Next(0, symbols.Length);
            _currentResult[i] = symbols[randomIndex];
        }
    }

    private void HandleReelStopped()
    {
        _reelsStoppedCount++;
        if (_reelsStoppedCount < reels.Length) return;

        EvaluateWin();
        _isSpinning = false;
        OnSpinStateChanged?.Invoke(false);
    }

    private void EvaluateWin()
    {
        // 1. Check for 3-of-a-kind Jackpot
        bool allMatch = true;
        SymbolData firstSymbol = _currentResult[0];

        for (int i = 1; i < _currentResult.Length; i++)
        {
            if (!IsSameSymbol(_currentResult[i], firstSymbol))
            {
                allMatch = false;
                break;
            }
        }

        if (allMatch)
        {
            int multiplier = Mathf.Clamp(firstSymbol.payoutMultiplier, 1, maxJackpotMultiplier);
            int payout = currentBet * multiplier;
            _balance += payout;
            OnStateUpdated?.Invoke(_balance, currentBet, payout, $"JACKPOT! 3x {firstSymbol.symbolName} (+{payout})");
            return;
        }

        // 2. Check for 2-of-a-kind Match (Premium = 2x, Standard = 1.5x)
        SymbolData pairedSymbol = GetPairedSymbol();
        if (pairedSymbol != null)
        {
            bool isPremium = IsPremiumSymbol(pairedSymbol);
            float pairMult = isPremium ? premiumPairMultiplier : standardPairMultiplier;
            int payout = Mathf.RoundToInt(currentBet * pairMult);

            _balance += payout;
            string label = isPremium ? $"BIG PAIR! 2x {pairedSymbol.symbolName}" : $"NICE PAIR! 2x {pairedSymbol.symbolName}";
            OnStateUpdated?.Invoke(_balance, currentBet, payout, $"{label} (+{payout})");
            return;
        }

        // 3. No match -> random chance for 1.5x Mystery Bonus (disabled during House Edge)
        if (!_isHouseEdgeActive && _rng.NextDouble() < mysteryBonusChance)
        {
            int bonusPayout = Mathf.RoundToInt(currentBet * mysteryBonusMultiplier);
            _balance += bonusPayout;
            OnStateUpdated?.Invoke(_balance, currentBet, bonusPayout, $"LUCKY BONUS! (+{bonusPayout})");
            return;
        }

        // 4. Standard loss
        OnStateUpdated?.Invoke(_balance, currentBet, 0, "Try Again!");
        if (_balance < currentBet)
        {
            OnOutOfCredits?.Invoke();
        }
    }

    private SymbolData GetPairedSymbol()
    {
        for (int i = 0; i < _currentResult.Length; i++)
        {
            for (int j = i + 1; j < _currentResult.Length; j++)
            {
                if (IsSameSymbol(_currentResult[i], _currentResult[j]))
                {
                    return _currentResult[i];
                }
            }
        }
        return null;
    }

    private bool IsPremiumSymbol(SymbolData target)
    {
        for (int i = 0; i < symbols.Length; i++)
        {
            if (IsSameSymbol(symbols[i], target))
            {
                return i >= symbols.Length / 2;
            }
        }
        return false;
    }

    private bool IsSameSymbol(SymbolData a, SymbolData b)
    {
        if (a.icon != null && b.icon != null)
        {
            return a.icon == b.icon;
        }
        return a.symbolName == b.symbolName;
    }

    public void ChangeBet(int delta)
    {
        if (_isSpinning) return;
        currentBet = Mathf.Clamp(currentBet + delta, minBet, maxBet);
        OnStateUpdated?.Invoke(_balance, currentBet, 0, $"Bet set to {currentBet}");
    }

    public void RefillBalance(int amount)
    {
        _balance += amount;
        _isHouseEdgeActive = false;
        RollNewDynamicThresholds(startingBalance);
        OnStateUpdated?.Invoke(_balance, currentBet, 0, "Credits refilled! Good luck!");
    }
}