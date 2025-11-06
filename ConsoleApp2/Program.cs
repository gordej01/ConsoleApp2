namespace ObserverDemo
{

    public class User
    {
        public string Name { get; }
        public string Email { get; }
        public string Phone { get; }

        public User(string name, string email, string phone)
        {
            Name = name;
            Email = email;
            Phone = phone;
        }
    }

    public class AccountEventArgs : EventArgs
    {
        public User User { get; }
        public decimal Amount { get; }
        public decimal Balance { get; }
        public string Message { get; }
        public DateTime Timestamp { get; } = DateTime.Now;

        public AccountEventArgs(User user, decimal amount, decimal balance, string message)
        {
            User = user;
            Amount = amount;
            Balance = balance;
            Message = message;
        }
    }

    public delegate void AccountEventHandler(object sender, AccountEventArgs e);

    public class Account
    {
        public User Owner { get; }
        public decimal Balance { get; private set; }

        public event AccountEventHandler MoneyDeposited;
        public event AccountEventHandler MoneyWithdrawn;
        public event AccountEventHandler OverdraftAttempted;
        public event AccountEventHandler LoggedIn;

        public Account(User owner, decimal initialBalance = 0m)
        {
            Owner = owner;
            Balance = initialBalance;
        }

        public void Login()
        {
            OnLoggedIn(new AccountEventArgs(Owner, 0, Balance, "Вход в аккаунт"));
        }

        public void Deposit(decimal amount, string reason = null)
        {
            if (amount <= 0) throw new ArgumentException("Сумма пополнения должна быть > 0");
            Balance += amount;
            OnMoneyDeposited(new AccountEventArgs(
                Owner, amount, Balance, reason ?? "Пополнение счёта"));
        }

        public void Withdraw(decimal amount, string reason = null)
        {
            if (amount <= 0) throw new ArgumentException("Сумма списания должна быть > 0");

            if (Balance - amount < 0)
            {
                OnOverdraftAttempted(new AccountEventArgs(
                    Owner, amount, Balance, "Попытка перерасхода"));
                return;
            }

            Balance -= amount;
            OnMoneyWithdrawn(new AccountEventArgs(
                Owner, amount, Balance, reason ?? "Списание со счёта"));
        }

        protected virtual void OnMoneyDeposited(AccountEventArgs e) => MoneyDeposited?.Invoke(this, e);
        protected virtual void OnMoneyWithdrawn(AccountEventArgs e) => MoneyWithdrawn?.Invoke(this, e);
        protected virtual void OnOverdraftAttempted(AccountEventArgs e) => OverdraftAttempted?.Invoke(this, e);
        protected virtual void OnLoggedIn(AccountEventArgs e) => LoggedIn?.Invoke(this, e);
    }

    public class EmailService
    {
        public void OnDeposit(object sender, AccountEventArgs e)
            => Console.WriteLine($"[EMAIL] {e.User.Email}: {e.Message}. +" +
                                 $"{e.Amount:C}. Баланс: {e.Balance:C}. Время: {e.Timestamp:T}");

        public void OnWithdraw(object sender, AccountEventArgs e)
            => Console.WriteLine($"[EMAIL] {e.User.Email}: {e.Message}. -" +
                                 $"{e.Amount:C}. Баланс: {e.Balance:C}. Время: {e.Timestamp:T}");

        public void OnOverdraft(object sender, AccountEventArgs e)
            => Console.WriteLine($"[EMAIL] {e.User.Email}: ОТКАЗ — {e.Message}. " +
                                 $"Запрошено: {e.Amount:C}, Баланс: {e.Balance:C}. Время: {e.Timestamp:T}");

        public void OnLogin(object sender, AccountEventArgs e)
            => Console.WriteLine($"[EMAIL] {e.User.Email}: {e.Message}. Баланс: {e.Balance:C}. Время: {e.Timestamp:T}");
    }

    public class SmsService
    {
        public void OnDeposit(object sender, AccountEventArgs e)
            => Console.WriteLine($"[SMS] {e.User.Phone}: +{e.Amount:C}. Баланс {e.Balance:C}");

        public void OnWithdraw(object sender, AccountEventArgs e)
            => Console.WriteLine($"[SMS] {e.User.Phone}: -{e.Amount:C}. Баланс {e.Balance:C}");

        public void OnOverdraft(object sender, AccountEventArgs e)
            => Console.WriteLine($"[SMS] {e.User.Phone}: Перерасход отклонён. " +
                                 $"Запрошено {e.Amount:C}, Баланс {e.Balance:C}");

        public void OnLogin(object sender, AccountEventArgs e)
            => Console.WriteLine($"[SMS] {e.User.Phone}: Вход выполнен. Баланс {e.Balance:C}");
    }

    public class PushService
    {
        public void OnDeposit(object sender, AccountEventArgs e)
            => Console.WriteLine($"[PUSH] {e.User.Name}: Пополнение {e.Amount:C} ✅ (Баланс {e.Balance:C})");

        public void OnWithdraw(object sender, AccountEventArgs e)
            => Console.WriteLine($"[PUSH] {e.User.Name}: Списание {e.Amount:C} ✅ (Баланс {e.Balance:C})");

        public void OnOverdraft(object sender, AccountEventArgs e)
            => Console.WriteLine($"[PUSH] {e.User.Name}: Перерасход отклонён ❌ (Баланс {e.Balance:C})");

        public void OnLogin(object sender, AccountEventArgs e)
            => Console.WriteLine($"[PUSH] {e.User.Name}: Вход выполнен 🔐 (Баланс {e.Balance:C})");
    }


    class Program
    {
        static void Main()
        {
            var user = new User(name: "Гордей", email: "gord@example.com", phone: "+380501112233");
            var account = new Account(user, initialBalance: 500m);

            var email = new EmailService();
            var sms = new SmsService();
            var push = new PushService();

            account.LoggedIn += email.OnLogin;
            account.LoggedIn += sms.OnLogin;

            account.MoneyDeposited += email.OnDeposit;
            account.MoneyDeposited += push.OnDeposit;

            account.MoneyWithdrawn += sms.OnWithdraw;
            account.MoneyWithdrawn += push.OnWithdraw;

            account.OverdraftAttempted += email.OnOverdraft;
            account.OverdraftAttempted += sms.OnOverdraft;
            account.OverdraftAttempted += push.OnOverdraft;

            account.Login();
            account.Deposit(300m, "Зачисление зарплаты");
            account.Withdraw(200m, "Оплата покупок");
            account.Withdraw(1000m, "Попытка снять больше, чем есть"); 

            account.MoneyDeposited -= push.OnDeposit;
            Console.WriteLine("\n— Отключили PUSH для пополнений —\n");

            account.Deposit(50m, "Кэшбэк");

            Console.WriteLine("\nГотово. Нажмите любую клавишу…");
            Console.ReadKey();
        }
    }
}
