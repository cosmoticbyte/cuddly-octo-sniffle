using System;

namespace SheruBhai.Economy
{
    public sealed class EconomyManager
    {
        public int Balance { get; private set; }
        public event Action<int> BalanceChanged;
        public EconomyManager(int startingMoney) => Restore(startingMoney);
        public bool TrySpend(int amount)
        {
            if (amount <= 0 || amount > Balance) return false;
            Balance -= amount;
            BalanceChanged?.Invoke(Balance);
            return true;
        }
        public bool TryCredit(int amount)
        {
            if (amount <= 0 || amount > int.MaxValue - Balance) return false;
            Balance += amount;
            BalanceChanged?.Invoke(Balance);
            return true;
        }
        public void Restore(int balance)
        {
            if (balance < 0) throw new ArgumentOutOfRangeException(nameof(balance));
            Balance = balance;
            BalanceChanged?.Invoke(Balance);
        }
    }
}
