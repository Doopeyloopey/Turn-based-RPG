using System.Security.Cryptography;

namespace OOP_final_project.Core
{
    // Register, log in and log out
    internal static class AuthManager
    {
        private const string AccountsFile = "accounts.txt";
        public const string PlayersRoot = "players";
        private const string AdminUsername = "admin";
        public const int MinPasswordLength = 6;
        private const int MaxFailedAttempts = 3;

        private const int LockSeconds = 30;
        private const int HashIterations = 100000;

        private static readonly string[] ReservedNames =
            { "admin", "administrator", "root", "system", "players", "con", "prn", "aux", "nul" };

        // One saved account
        private class Account
        {
            public string Username { get; set; }
            public UserRole Role { get; set; }
            public string Salt { get; set; }
            public string Hash { get; set; }
        }

        private static readonly Dictionary<string, int> failedAttempts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, DateTime> lockedUntil =
            new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        public static User CurrentUser { get; private set; }
        public static string CurrentUsername => CurrentUser?.Username;
        public static bool IsAdmin => CurrentUser != null && CurrentUser.CanUseAdminMode;

        private static List<Account> LoadAccounts()
        {
            List<Account> list = new List<Account>();
            if (!File.Exists(AccountsFile)) return list;

            foreach (string line in File.ReadAllLines(AccountsFile))
            {
                string[] parts = line.Split('|');
                if (parts.Length != 4) continue;
                if (!Enum.TryParse(parts[1], true, out UserRole role)) continue;

                list.Add(new Account { Username = parts[0], Role = role, Salt = parts[2], Hash = parts[3] });
            }
            return list;
        }

        private static void SaveAccounts(List<Account> list)
        {
            List<string> lines = new List<string>();
            foreach (Account a in list)
            {
                lines.Add($"{a.Username}|{a.Role}|{a.Salt}|{a.Hash}");
            }
            File.WriteAllLines(AccountsFile, lines);
        }

        private static Account FindAccount(List<Account> list, string username)
        {
            foreach (Account a in list)
            {
                if (string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase)) return a;
            }
            return null;
        }

        private static string HashPassword(string password, byte[] salt)
        {
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, HashIterations, HashAlgorithmName.SHA256, 32);
            return Convert.ToBase64String(hash);
        }

        private static bool VerifyPassword(string password, string saltBase64, string hashBase64)
        {
            byte[] salt = Convert.FromBase64String(saltBase64);
            byte[] expected = Convert.FromBase64String(hashBase64);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, HashIterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }

        private static Account NewAccount(string username, string password, UserRole role)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            return new Account
            {
                Username = username,
                Role = role,
                Salt = Convert.ToBase64String(salt),
                Hash = HashPassword(password, salt)
            };
        }

        public static bool AdminExists()
        {
            foreach (Account a in LoadAccounts())
            {
                if (a.Role == UserRole.Admin) return true;
            }
            return false;
        }

        public static void CreateAdmin(string password)
        {
            if (AdminExists()) throw new AuthException("An admin account already exists.");
            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
                throw new WeakPasswordException($"Enter a password of at least {MinPasswordLength} characters.");

            try
            {
                List<Account> accounts = LoadAccounts();
                accounts.Add(NewAccount(AdminUsername, password, UserRole.Admin));
                SaveAccounts(accounts);
            }
            catch (IOException ex)
            {
                throw new AccountStorageException("Could not save the account: " + ex.Message);
            }
        }

        public static void ValidateNewUsername(string username)
        {
            username = (username ?? "").Trim();

            if (username.Length < 3 || username.Length > 15) throw new InvalidUsernameException("The username needs 3 to 15 characters.");

            foreach (char c in username)
            {
                if (!(c < 128 && char.IsLetterOrDigit(c))) throw new InvalidUsernameException("Use letters and numbers only (no spaces or symbols).");
            }

            string lower = username.ToLowerInvariant();
            bool deviceName = (lower.StartsWith("com") || lower.StartsWith("lpt")) && lower.Length == 4 && char.IsDigit(lower[3]);
            if (Array.IndexOf(ReservedNames, lower) >= 0 || deviceName) throw new InvalidUsernameException("That username is reserved.");

            if (FindAccount(LoadAccounts(), username) != null) throw new UsernameTakenException("That username is already taken.");
        }

        public static void Register(string username, string password)
        {
            ValidateNewUsername(username);

            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
                throw new WeakPasswordException($"Enter a password of at least {MinPasswordLength} characters.");

            username = username.Trim();
            try
            {
                List<Account> accounts = LoadAccounts();
                accounts.Add(NewAccount(username, password, UserRole.Player));
                SaveAccounts(accounts);
                Directory.CreateDirectory(Path.Combine(PlayersRoot, username));
            }
            catch (IOException ex)
            {
                throw new AccountStorageException("Could not save the account: " + ex.Message);
            }
        }

        public static void Login(string username, string password)
        {
            username = (username ?? "").Trim();
            password = password ?? "";

            if (lockedUntil.TryGetValue(username, out DateTime until) && until > DateTime.Now)
            {
                int seconds = (int)Math.Ceiling((until - DateTime.Now).TotalSeconds);
                throw new AccountLockedException($"Too many wrong attempts. Try again in {seconds} seconds.");
            }

            Account account = FindAccount(LoadAccounts(), username);
            bool correct = false;
            if (account != null)
            {
                try
                {
                    correct = VerifyPassword(password, account.Salt, account.Hash);
                }
                catch (FormatException)
                {
                    correct = false;
                }
            }

            if (!correct)
            {
                int fails = failedAttempts.TryGetValue(username, out int old) ? old + 1 : 1;
                failedAttempts[username] = fails;

                if (fails >= MaxFailedAttempts)
                {
                    failedAttempts[username] = 0;
                    lockedUntil[username] = DateTime.Now.AddSeconds(LockSeconds);
                    throw new AccountLockedException($"Too many wrong attempts. This account is locked for {LockSeconds} seconds.");
                }
                throw new WrongCredentialsException("Wrong username or password.");
            }

            failedAttempts.Remove(username);
            lockedUntil.Remove(username);

            if (account.Role == UserRole.Admin)
            {
                CurrentUser = new AdminUser(account.Username);
                FileManager.CurrentOwner = null;
            }
            else
            {
                CurrentUser = new PlayerUser(account.Username);
                FileManager.CurrentOwner = account.Username;
            }
        }

        public static void Logout()
        {
            CurrentUser = null;
            FileManager.CurrentOwner = null;
        }

        public static void ChangePassword(string oldPassword, string newPassword)
        {
            if (CurrentUser == null) throw new AuthException("You are not logged in.");

            string username = CurrentUser.Username;
            oldPassword = oldPassword ?? "";
            newPassword = newPassword ?? "";

            if (newPassword.Length < MinPasswordLength)
                throw new WeakPasswordException($"Enter a password of at least {MinPasswordLength} characters.");

            if (lockedUntil.TryGetValue(username, out DateTime until) && until > DateTime.Now)
            {
                int seconds = (int)Math.Ceiling((until - DateTime.Now).TotalSeconds);
                throw new AccountLockedException($"Too many wrong attempts. Try again in {seconds} seconds.");
            }

            List<Account> accounts = LoadAccounts();
            Account account = FindAccount(accounts, username);
            if (account == null) throw new AuthException("This account no longer exists.");

            bool correct = false;
            try
            {
                correct = VerifyPassword(oldPassword, account.Salt, account.Hash);
            }
            catch (FormatException)
            {
                correct = false;
            }

            if (!correct)
            {
                int fails = failedAttempts.TryGetValue(username, out int old) ? old + 1 : 1;
                failedAttempts[username] = fails;

                if (fails >= MaxFailedAttempts)
                {
                    failedAttempts[username] = 0;
                    lockedUntil[username] = DateTime.Now.AddSeconds(LockSeconds);
                    throw new AccountLockedException($"Too many wrong attempts. Password changes are locked for {LockSeconds} seconds.");
                }
                throw new WrongCredentialsException("The current password is wrong.");
            }

            failedAttempts.Remove(username);
            lockedUntil.Remove(username);

            if (newPassword == oldPassword) throw new WeakPasswordException("The new password must be different from the current one.");

            try
            {
                byte[] salt = RandomNumberGenerator.GetBytes(16);
                account.Salt = Convert.ToBase64String(salt);
                account.Hash = HashPassword(newPassword, salt);
                SaveAccounts(accounts);
            }
            catch (IOException ex)
            {
                throw new AccountStorageException("Could not save the account: " + ex.Message);
            }
        }

        public static List<string> GetPlayerNames()
        {
            List<string> names = new List<string>();
            if (!File.Exists(AccountsFile)) return names;

            foreach (Account a in LoadAccounts())
            {
                if (a.Role == UserRole.Player) names.Add(a.Username);
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }

        public static List<string> GetPlayerNamesByCreation()
        {
            List<string> names = new List<string>();
            if (!File.Exists(AccountsFile)) return names;

            foreach (Account a in LoadAccounts())
            {
                if (a.Role == UserRole.Player) names.Add(a.Username);
            }
            return names;
        }

        public static bool DeletePlayer(string username, out string folderProblem)
        {
            folderProblem = null;

            List<Account> accounts = LoadAccounts();
            Account account = FindAccount(accounts, username);
            if (account == null || account.Role != UserRole.Player)
            {
                folderProblem = "That account does not exist.";
                return false;
            }

            string folder = Path.Combine(PlayersRoot, account.Username);
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
            catch (IOException ex)
            {
                folderProblem = ex.Message;
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                folderProblem = ex.Message;
                return false;
            }

            accounts.Remove(account);
            SaveAccounts(accounts);
            return true;
        }
    }
}
