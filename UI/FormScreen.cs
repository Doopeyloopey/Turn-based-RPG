using Spectre.Console;
using Spectre.Console.Rendering;

namespace OOP_final_project.UI
{
    // One input box of a form
    internal class FormField
    {
        public string Label { get; }
        public string Hint { get; }
        public bool IsSecret { get; }
        public int MaxLength { get; }
        public string Value { get; set; }

        public FormField(string label, string hint, bool isSecret, int maxLength)
        {
            Label = label;
            Hint = hint;
            IsSecret = isSecret;
            MaxLength = maxLength;
            Value = "";
        }
    }

    // Input form for Log In and Register
    internal static class FormScreen
    {
        private const int FieldWidth = 46;

        public static bool Show(
            string title,
            string buttonText,
            List<FormField> fields,
            int startField,
            string message,
            string messageColor)
        {
            int buttonIndex = fields.Count;
            int active = Math.Max(0, Math.Min(startField, buttonIndex));
            string note = message;
            bool submitted = false;

            AnsiConsole.Clear();
            TitleScreen.DrawBanner();

            AnsiConsole.Live(Build(title, buttonText, fields, active, note, messageColor))
                .AutoClear(false)
                .Start(ctx =>
                {
                    ctx.Refresh();
                    bool finished = false;

                    while (!finished)
                    {
                        do
                        {
                            ConsoleKeyInfo key = Console.ReadKey(true);
                            bool shift = (key.Modifiers & ConsoleModifiers.Shift) != 0;

                            if (key.Key == ConsoleKey.UpArrow || (key.Key == ConsoleKey.Tab && shift))
                            {
                                if (active == 0) active = buttonIndex;
                                else active = active - 1;
                            }
                            else if (key.Key == ConsoleKey.DownArrow || key.Key == ConsoleKey.Tab)
                            {
                                if (active == buttonIndex) active = 0;
                                else active = active + 1;
                            }
                            else if (key.Key == ConsoleKey.Enter)
                            {
                                if (active < buttonIndex - 1)
                                {
                                    active = active + 1;
                                }
                                else
                                {
                                    submitted = true;
                                    finished = true;
                                }
                            }
                            else if (key.Key == ConsoleKey.Escape)
                            {
                                finished = true;
                            }
                            else if (key.Key == ConsoleKey.Backspace)
                            {
                                if (active < buttonIndex && fields[active].Value.Length > 0)
                                {
                                    string text = fields[active].Value;
                                    fields[active].Value = text.Substring(0, text.Length - 1);
                                    note = "";
                                }
                            }
                            else if (active < buttonIndex && !char.IsControl(key.KeyChar) && fields[active].Value.Length < fields[active].MaxLength)
                            {
                                fields[active].Value = fields[active].Value + key.KeyChar;
                                note = "";
                            }
                        }
                        while (!finished && Console.KeyAvailable);

                        ctx.UpdateTarget(Build(title, buttonText, fields, active, note, messageColor));
                        ctx.Refresh();
                    }
                });

            return submitted;
        }

        private static IRenderable Build(
            string title,
            string buttonText,
            List<FormField> fields,
            int active,
            string note,
            string messageColor)
        {
            List<IRenderable> parts = new List<IRenderable>();

            for (int i = 0; i < fields.Count; i++)
            {
                bool isActive = (i == active);
                parts.Add(BuildField(fields[i], isActive));
            }

            parts.Add(new Markup(" "));
            if (note != "") parts.Add(new Markup($"[{messageColor}]{Markup.Escape(note)}[/]"));
            else parts.Add(new Markup("[grey]Fill in the boxes, then press Enter.[/]"));
            parts.Add(new Markup(" "));

            string button;
            if (active == fields.Count) button = $"[bold black on yellow] {Markup.Escape(buttonText)} [/]";
            else button = $"[white][[ {Markup.Escape(buttonText)} ]][/]";
            parts.Add(new Markup(button));

            Panel form = new Panel(new Rows(parts))
            {
                Header = new PanelHeader($"[bold yellow]{title}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(2, 1),
                Width = FieldWidth + 6
            };

            return new Rows(
                Align.Center(form),
                Align.Center(new Markup("[grey]Tab / Up / Down: switch box   Enter: next or send   Esc: back[/]"))
            );
        }

        private static IRenderable BuildField(FormField field, bool isActive)
        {
            string shown = field.Value;
            if (field.IsSecret) shown = new string('*', field.Value.Length);

            int room = FieldWidth - 5;
            if (shown.Length > room) shown = shown.Substring(shown.Length - room);

            string text = Markup.Escape(shown);
            if (isActive) text = text + "[yellow]▌[/]";
            if (field.Value.Length == 0) text = text + $"[grey]{Markup.Escape(field.Hint)}[/]";

            string color = "grey";
            if (isActive) color = "yellow";

            return new Panel(new Markup(text))
            {
                Header = new PanelHeader($"[{color}]{Markup.Escape(field.Label)}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = Style.Parse(color),
                Padding = new Padding(1, 0, 1, 0),
                Width = FieldWidth
            };
        }
    }
}
