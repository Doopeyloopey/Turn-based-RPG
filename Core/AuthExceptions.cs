namespace OOP_final_project.Core
{
    // Custom exceptions for login and accounts
    internal class AuthException : ApplicationException
    {
        public AuthException(string message) : base(message) { }
    }

    internal class WrongCredentialsException : AuthException
    {
        public WrongCredentialsException(string message) : base(message) { }
    }

    internal class AccountLockedException : AuthException
    {
        public AccountLockedException(string message) : base(message) { }
    }

    internal class InvalidUsernameException : AuthException
    {
        public InvalidUsernameException(string message) : base(message) { }
    }

    internal class UsernameTakenException : AuthException
    {
        public UsernameTakenException(string message) : base(message) { }
    }

    internal class WeakPasswordException : AuthException
    {
        public WeakPasswordException(string message) : base(message) { }
    }

    internal class AccountStorageException : AuthException
    {
        public AccountStorageException(string message) : base(message) { }
    }
}
