using OOP_final_project.Core;
using OOP_final_project.Managers;
using OOP_final_project.UI;
using Spectre.Console;

namespace OOP_final_project
{
    // Starting point of the program
    internal class Program
    {
        private const int RecentBattlesShown = 15;

        public static void Main(string[] args) 
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            GameConfig.Load();
       
            bool running = true;

            while (running)
            {
                bool loggedIn;
                try
                {
                    loggedIn = LoginScreen.Run();
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                    continue;
                }

                if (!loggedIn) break;

                int menuIndex = 0; 
                bool inSession = true;

                while (inSession && running)
                {
                    try
                    {
                        menuIndex = TitleScreen.Show(menuIndex); 

                        string action;  
                        if (AuthManager.IsAdmin) action = new[] { "mode", "password", "logout", "exit" }[menuIndex];  
                        else action = new[] { "mode", "howto", "history", "settings", "exit" }[menuIndex];  

                        if (action == "mode")
                        {
                            if (AuthManager.IsAdmin) AdminManager.RunAdminMenu();
                            else CampaignManager.RunCampaignMode();
                        }
                        else if (action == "howto")
                        {
                            TitleScreen.ShowHowToPlay();
                        }
                        else if (action == "history")
                        {
                            AnsiConsole.Clear();
                            PlayerStatsMenu.ShowMyRecord(AuthManager.CurrentUsername);
                            AnsiConsole.Write(new Spectre.Console.Rule("[bold cyan]BATTLE HISTORY (RECENT)[/]"));
                            FileManager.ViewBattleHistory(RecentBattlesShown, true);
                            UIHelper.Pause();
                        }
                        else if (action == "password")  
                        {
                            SettingsScreen.ChangePassword();   
                        }
                        else if (action == "settings")  
                        {
                            if (SettingsScreen.Run()) inSession = false;   
                        }
                        else if (action == "logout")
                        {
                            AuthManager.Logout();
                            inSession = false;
                        }
                        else running = false;
                    }
                    catch (Exception ex)
                    {
                        ShowError(ex);
                    }
                }
            }
        }

        private static void ShowError(Exception ex)
        {
            AnsiConsole.Clear();

            string text =
                $"[grey]Details:[/] {Markup.Escape(ex.Message)}\n\n" +
                "The game goes back to the menu. Anything saved earlier is still on disk.\n" +
                "[grey]If it keeps happening, note what you were doing.[/]";

            AnsiConsole.Write(new Panel(new Markup(text))
            {
                Header = new PanelHeader("[bold red]SOMETHING WENT WRONG[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Red),
                Padding = new Padding(1, 0, 1, 0),
                Width = HighlightMenu.PanelWidth
            });
            UIHelper.Pause("Press any key to return to the menu...");  
        }
    }
}
