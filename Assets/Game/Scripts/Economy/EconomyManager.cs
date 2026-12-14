using System;
using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai.Economy
{
    public enum TransactionKind { Credit, Spend }

    [Serializable]
    public sealed class EconomyTransaction
    {
        public TransactionKind kind;
        public int amount;
        public int balanceAfter;
        public string reason;
    }

    public sealed class EconomyManager
    {
        public const string CurrencySymbol = "\u20B9";
        private const int MaxLedgerEntries = 64;
        private readonly List<EconomyTransaction> ledger = new List<EconomyTransaction>();

        public int Balance { get; private set; }
        public int TotalEarned { get; private set; }
        public int TotalSpent { get; private set; }
        public IReadOnlyList<EconomyTransaction> Transactions => ledger;
        public event Action<int> BalanceChanged;
        public event Action<EconomyTransaction> TransactionRecorded;

        public EconomyManager(int startingMoney) => Restore(startingMoney);

        public static string FormatRupees(int amount) => CurrencySymbol + amount;

        public static int CalculateReward(int baseReward, int bonusReward = 0, float multiplier = 1f)
        {
            if (baseReward < 0 || bonusReward < 0 || float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier <= 0f)
                return 0;
            long raw = (long)baseReward + bonusReward;
            double scaled = Math.Round(raw * (double)multiplier, MidpointRounding.AwayFromZero);
            if (scaled <= 0d) return 0;
            if (scaled >= int.MaxValue) return int.MaxValue;
            return (int)scaled;
        }

        public bool CanAfford(int amount) => amount > 0 && amount <= Balance;

        public bool TrySpend(int amount) => TrySpend(amount, "Purchase");

        public bool TrySpend(int amount, string reason)
        {
            if (amount <= 0 || amount > Balance) return false;
            Balance -= amount;
            if (TotalSpent <= int.MaxValue - amount) TotalSpent += amount;
            Record(TransactionKind.Spend, amount, string.IsNullOrWhiteSpace(reason) ? "Purchase" : reason);
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public bool TryCredit(int amount) => TryCredit(amount, "Reward");

        public bool TryCredit(int amount, string reason)
        {
            if (amount <= 0 || amount > int.MaxValue - Balance) return false;
            Balance += amount;
            if (TotalEarned <= int.MaxValue - amount) TotalEarned += amount;
            Record(TransactionKind.Credit, amount, string.IsNullOrWhiteSpace(reason) ? "Reward" : reason);
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public void Restore(int balance) => Restore(balance, 0, 0);

        public void Restore(int balance, int totalEarned, int totalSpent)
        {
            if (balance < 0) throw new ArgumentOutOfRangeException(nameof(balance));
            if (totalEarned < 0) throw new ArgumentOutOfRangeException(nameof(totalEarned));
            if (totalSpent < 0) throw new ArgumentOutOfRangeException(nameof(totalSpent));
            Balance = balance;
            TotalEarned = totalEarned;
            TotalSpent = totalSpent;
            ledger.Clear();
            BalanceChanged?.Invoke(Balance);
        }

        private void Record(TransactionKind kind, int amount, string reason)
        {
            var entry = new EconomyTransaction
            {
                kind = kind,
                amount = amount,
                balanceAfter = Balance,
                reason = reason
            };
            ledger.Add(entry);
            if (ledger.Count > MaxLedgerEntries) ledger.RemoveAt(0);
            TransactionRecorded?.Invoke(entry);
        }
    }
}
