using OOP_final_project.UI;
using Spectre.Console;

namespace OOP_final_project.Core
{
    // Log In / Register / Exit screen
    internal static class LoginScreen
    {
        private static readonly string[] Labels = { "Log in", "Register", "Exit" };

        public static bool Run()
        {
            EnsureAdminExists();

            int index = 0;
            while (true)
            {
                index = SplitMenu.Show("ACCOUNT", Labels, null, null, DrawLoginHeader, index, Labels.Length - 1);

                if (index == 0)
                {
                    if (DoLogin()) return true;
                }
                else if (index == 1) DoRegister();
                else return false;
            }
        }

        private static void DrawLoginHeader()
        {
            TitleScreen.DrawBanner();
            var panel = new Panel(new Markup("[bold]This game is for players aged 8 and above only.[/]").Centered())
            {
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Yellow),
                Padding = new Padding(1, 0, 1, 0),
                Width = HighlightMenu.PanelWidth

            };
            AnsiConsole.Write(Align.Center(panel));
            AnsiConsole.WriteLine();
        }

        private static void EnsureAdminExists()
        {
            if (AuthManager.AdminExists()) return;

            AnsiConsole.Clear();
            TitleScreen.DrawBanner();
            AnsiConsole.Write(Align.Center(new Panel(new Markup(
                "[bold]FIRST-TIME SETUP[/]\n\n" +
                "No admin account exists yet.\n" +
                "Choose the admin password (the username is [yellow]admin[/]).\n" +
                "[grey]Keep it private: only the developer should know it.[/]"))
            {
                Border = BoxBorder.Rounded,
                Padding = new Padding(2, 1),
                Expand = false
            }));
            AnsiConsole.WriteLine();

            while (true)
            {
                string pass = AnsiConsole.Prompt(
                    new TextPrompt<string>($"[yellow]New admin password[/] [grey]({AuthManager.MinPasswordLength}+ characters, Enter to skip)[/]:")
                        .Secret().AllowEmpty());
                if (string.IsNullOrEmpty(pass)) return;

                if (pass.Length < AuthManager.MinPasswordLength)
                {
                    AnsiConsole.MarkupLine($"[red][[Error]]: Enter a password of at least {AuthManager.MinPasswordLength} characters.[/]");
                    continue;
                }

                string again = AnsiConsole.Prompt(
                    new TextPrompt<string>("[yellow]Repeat the password[/]:").Secret().AllowEmpty());
                if (again != pass)
                {
                    AnsiConsole.MarkupLine("[red][[Error]]: The two passwords do not match. Try again.[/]");
                    continue;
                }

                try
                {
                    AuthManager.CreateAdmin(pass);
                }
                catch (AuthException ex)
                {
                    AnsiConsole.MarkupLine($"[red][[Error]]: {Markup.Escape(ex.Message)}[/]");
                    UIHelper.Pause();
                    return;
                }

                AnsiConsole.MarkupLine("\n[green]Admin account created. Log in with the username [bold]admin[/].[/]");
                UIHelper.Pause();
                return;
            }
        }

        private static bool DoLogin()
        {
            List<FormField> fields = new List<FormField>();
            fields.Add(new FormField("Username", "Enter Username", false, 15));
            fields.Add(new FormField("Password", "Enter Password", true, 40));

            string message = "";
            int startField = 0;

            while (true)
            {
                bool submitted = FormScreen.Show("LOG IN", "Log in", fields, startField, message, "red");
                if (!submitted) return false;

                string user = fields[0].Value.Trim();
                string pass = fields[1].Value;

                if (user == "" || pass == "")
                {
                    message = "Enter your username and password.";
                    if (user == "") startField = 0;
                    else startField = 1;
                    continue;
                }

                try
                {
                    AuthManager.Login(user, pass);
                }
                catch (WrongCredentialsException ex)
                {
                    if (!ShowLoginFailed(ex.Message)) return false;
                    fields[1].Value = "";
                    message = "";
                    startField = 1;
                    continue;
                }
                catch (AccountLockedException ex)
                {
                    if (!ShowLoginFailed(ex.Message)) return false;
                    fields[1].Value = "";
                    message = "";
                    startField = 1;
                    continue;
                }

                AnsiConsole.Clear();
                TitleScreen.DrawBanner();
                ShowWelcome();
                UIHelper.Pause("Press any key to continue...");
                return true;
            }
        }

        private static bool ShowLoginFailed(string error)
        {
            string[] choices = { "Try again", "Back to the account menu" };
            int pick = HighlightMenu.Show(
                "LOGIN FAILED",
                choices,
                null,
                TitleScreen.DrawBanner,
                0,
                1,
                subtitle: error,
                titleColor: "red",
                borderColor: "red");

            return pick == 0;
        }

        private static void ShowWelcome()
        {
            string text;
            string heading = "WELCOME";

            if (AuthManager.IsAdmin)
            {
                int players = 0;
                int slots = 0;
                foreach (string name in AuthManager.GetPlayerNames())
                {
                    players++;
                    slots += FileManager.CountSavedSlotsFor(name);
                }

                heading = "WELCOME BACK";
                text = $"[cyan]Role[/]              {AuthManager.CurrentUser.RoleName}\n" +
                       $"[cyan]Registered[/]        {players} player(s)\n" +
                       $"[cyan]Save slots used[/]   {slots}";
            }
            else
            {
                text = $"[cyan]Role[/]          {AuthManager.CurrentUser.RoleName}\n" +
                       $"[cyan]Save slots[/]    {FileManager.CountSavedSlots()}/5 used\n";

                int last = FileManager.GetLastSavedSlot();
                if (last == 0)
                {
                    text += "[grey]No heroes yet. Start a new game from Campaign Mode.[/]";
                }
                else
                {
                    heading = "WELCOME BACK";
                    SlotInfo info = FileManager.GetSlotInfo(last);
                    if (info.Corrupted)
                        text += $"[cyan]Last played[/]   [yellow]corrupted slot[/] [grey](Slot {last})[/]";
                    else
                        text += $"[cyan]Last played[/]   {Markup.Escape(info.Name)} the {Markup.Escape(info.ClassName)} · Lv {Markup.Escape(info.Level)} · Stage {Markup.Escape(info.Stage)} [grey](Slot {last})[/]";
                }
            }

            AnsiConsole.Write(Align.Center(new Panel(new Markup(text))
            {
                Header = new PanelHeader($"[bold green]{heading}, {Markup.Escape(AuthManager.CurrentUsername.ToUpper())}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Green),
                Padding = new Padding(2, 1),
                Expand = false
            }));
            AnsiConsole.WriteLine();
        }

        private static void DoRegister()
        {
            if (!UIHelper.Confirm("AGE CHECK", "Are you 8 years old or older?", "Yes, I am 8 or older", "No, I am younger", false))
            {
                ShowResult(null, "This game is for players aged 8 and above only.", "red");
                return;
            }

            List<FormField> fields = new List<FormField>();
            fields.Add(new FormField("Username", "3-15 letters or numbers", false, 15));
            fields.Add(new FormField("Password", $"at least {AuthManager.MinPasswordLength} characters", true, 40));
            fields.Add(new FormField("Repeat password", "type the password again", true, 40));

            string message = "";
            int startField = 0;

            while (true)
            {
                bool submitted = FormScreen.Show("REGISTER A PLAYER ACCOUNT", "Create account", fields, startField, message, "red");
                if (!submitted) return;

                string user = fields[0].Value.Trim();
                string pass = fields[1].Value;
                string again = fields[2].Value;

                try
                {
                    AuthManager.ValidateNewUsername(user);
                }
                catch (InvalidUsernameException ex)
                {
                    message = ex.Message;
                    startField = 0;
                    continue;
                }
                catch (UsernameTakenException ex)
                {
                    message = ex.Message;
                    startField = 0;
                    continue;
                }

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
                    AuthManager.Register(user, pass);
                    ShowResult("ACCOUNT CREATED", $"Account {user} created. You can log in now.", "green");
                }
                catch (AuthException ex)
                {
                    ShowResult("COULD NOT CREATE THE ACCOUNT", ex.Message, "red");
                }
                return;
            }
        }

        internal static void ShowResult(string title, string message, string color)
        {
            AnsiConsole.Clear();
            TitleScreen.DrawBanner();
            AnsiConsole.Write(Align.Center(new Panel(new Markup($"[{color}]{Markup.Escape(message)}[/]"))
            {
                Header = new PanelHeader($"[{color}]{title}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = Style.Parse(color),
                Padding = new Padding(2, 1),
                Expand = false
            }));
            UIHelper.Pause();
        }
    }
}
