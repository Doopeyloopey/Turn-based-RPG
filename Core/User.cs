namespace OOP_final_project.Core
{
    // Types of user
    internal enum UserRole
    {
        Admin,
        Player
    }

    // Base class of a logged-in account
    internal abstract class User
    {
        public string Username { get; }

        public abstract UserRole Role { get; }
        public abstract bool CanUseAdminMode { get; }
        public abstract bool HasSaveSlots { get; }

        public string RoleName => Role.ToString();

        protected User(string username)
        {
            Username = username;
        }
    }

    // Admin account
    internal class AdminUser : User
    {
        public AdminUser(string username) : base(username) { }

        public override UserRole Role => UserRole.Admin;
        public override bool CanUseAdminMode => true;
        public override bool HasSaveSlots => false;
    }

    // Player account
    internal class PlayerUser : User
    {
        public PlayerUser(string username) : base(username) { }

        public override UserRole Role => UserRole.Player;
        public override bool CanUseAdminMode => false;
        public override bool HasSaveSlots => true;
    }
}
