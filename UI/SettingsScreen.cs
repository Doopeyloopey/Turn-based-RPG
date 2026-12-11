using OOP_final_project.Core;
using Spectre.Console;

namespace OOP_final_project.UI
{
    // Player settings and change password
    internal static class SettingsScreen
    {
        private const int LabelWidth = 12;

        public static bool Run()
        {
            string[] labels = { "Change password", "Delete a save slot", "Delete my account", "Log out", "Back" };
            int index = 0;

            while (true)
            {
                index = SplitMenu.Show("SETTINGS", labels, null, null, DrawSettingsHeader, index, labels.Length - 1);

                if (index == 0) ChangePassword();
                else if (index == 1) DeleteSaveSlot();
                else if (index == 2)
                {
                    if (DeleteMyAccount()) return true;
                }
                else if (index == 3)
                {
                    AuthManager.Logout();
                    return true;
                }
                else return false;
            }
        }

        private static void DeleteSaveSlot()
        {
            int slot = SlotMenu.Pick("SELECT THE SLOT TO DELETE");
            if (slot == 0) return;

            if (!FileManager.SlotHasData(slot))
            {
                AnsiConsole.MarkupLine("\n[yellow]That slot is already empty.[/]");
                UIHelper.Pause();
                return;
            }

            bool sure = UIHelper.Confirm(
                "DELETE SAVE SLOT",
                $"Delete Slot {slot}? This cannot be undone.",
                "Yes, delete it",
                "No, keep it",
                true);
            if (!sure) return;

            if (FileManager.DeleteSlot(slot))
                AnsiConsole.MarkupLine($"\n[green][[Success]]: Slot {slot} deleted.[/]");
            UIHelper.Pause();
        }

        private static bool DeleteMyAccount()
        {
            string owner = AuthManager.CurrentUsername;

            bool sure = UIHelper.Confirm(
                "DELETE MY ACCOUNT",
                $"Delete your account '{owner}' and ALL of your saves and statistics? This cannot be undone.",
                "Yes, delete my account",
                "No, keep my account",
                true);
            if (!sure) return false;

            string problem;
            if (AuthManager.DeletePlayer(owner, out problem))
            {
                AuthManager.Logout();
                LoginScreen.ShowResult("ACCOUNT DELETED", $"The account '{Markup.Escape(owner)}' and its saves were deleted.", "green");
                return true;
            }

            AnsiConsole.MarkupLine($"\n[red][[Error]]: Could not delete your account: {Markup.Escape(problem)}[/]");
            AnsiConsole.MarkupLine("[grey]Your account was kept. Close anything using your player folder (File Explorer, OneDrive) and try again.[/]");
            UIHelper.Pause();
            return false;
        }

        private static void DrawSettingsHeader()
        {
            TitleScreen.DrawBanner();

            string owner = AuthManager.CurrentUsername;
            List<string> lines = new List<string>();
            lines.Add($"[cyan]{"Save slots".PadRight(LabelWidth)}[/]{FileManager.CountSavedSlots()}/5 in use");

            for (int mode = 0; mode < GameConfig.DifficultyNames.Length; mode++)
            {
                PlayerStats stats = StatsManager.Load(owner, mode);
                string label = GameConfig.DifficultyNames[mode].PadRight(LabelWidth);

                if (stats.TotalBattles == 0) lines.Add($"[cyan]{label}[/][grey]no battles yet[/]");
                else lines.Add($"[cyan]{label}[/]{stats.TotalBattles} battles   [green]{stats.WinRate:0.0}%[/] won");
            }

            AnsiConsole.Write(Align.Center(new Panel(new Markup(string.Join("\n", lines)))
            {
                Header = new PanelHeader($"[bold yellow]{Markup.Escape(owner)}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(1, 0, 1, 0),
                Width = HighlightMenu.PanelWidth
            }));
            AnsiConsole.WriteLine();
        }

        public static void ChangePassword()
        {
            List<FormField> fields = new List<FormField>();
            fields.Add(new FormField("Current password", "type your current password", true, 40));
            fields.Add(new FormField("New password", $"at least {AuthManager.MinPasswordLength} characters", true, 40));
            fields.Add(new FormField("Repeat new password", "type the new password again", true, 40));

            string message = "";
            int startField = 0;

            while (true)
            {
                bool submitted = FormScreen.Show("CHANGE PASSWORD", "Change password", fields, startField, message, "red");
                if (!submitted) return;

                string current = fields[0].Value;
                string pass = fields[1].Value;
                string again = fields[2].Value;

                if (pass.Length < AuthManager.MinPasswordLength)
                {
                    message = $"Enter a password of at least {AuthManager.MinPasswordLength} characters (you typed {pass.Length}).";
                    fields[1].Value = "";
                    fields[2].Value = "";
                    startField = 1;
                    continue;
                }

                if (pass != again)
                {
                    message = "The two passwords do not match. Type them again.";
                    fields[1].Value = "";
                    fields[2].Value = "";
                    startField = 1;
                    continue;
                }

                try
                {
                    AuthManager.ChangePassword(current, pass);
                }
                catch (AuthException ex)
                {
                    message = ex.Message;
                    fields[0].Value = "";
                    startField = 0;
                    continue;
                }

                LoginScreen.ShowResult("PASSWORD CHANGED", "Your password was changed. Use it the next time you log in.", "green");
                return;
            }
        }
    }
}
