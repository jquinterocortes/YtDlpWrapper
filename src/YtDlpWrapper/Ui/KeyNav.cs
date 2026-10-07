using Spectre.Console;
using Spectre.Console.Rendering;
using YtDlpWrapper.Localization;

namespace YtDlpWrapper.Ui;

/// <summary>Keyboard-driven menu navigation shared by every menu in the app:
/// Up/Down (and Home/End/PageUp/PageDown) move, Enter or Right selects, Esc or
/// Left goes back. Space toggles items in the multi-select variant. Falls back
/// to Spectre's prompts when the console is not interactive (redirected input).</summary>
public static class KeyNav
{
    /// <summary>Shows a single-choice menu. Returns the chosen index, or -1 when the
    /// user goes back with Esc/Left.</summary>
    public static int Select(string title, IReadOnlyList<string> choices, int pageSize = 8)
    {
        if (choices.Count == 0)
        {
            return -1;
        }

        if (!IsInteractive())
        {
            return FallbackSelect(title, choices, pageSize);
        }

        var window = new WindowState();
        AnsiConsole.Cursor.Hide();
        try
        {
            AnsiConsole.MarkupLine(title);
            AnsiConsole.MarkupLine(HintSingle());
            AnsiConsole.Live(RenderSingle(window, choices, pageSize)).Start(ctx =>
            {
                ctx.Refresh();
                while (true)
                {
                    var key = Console.ReadKey(intercept: true).Key;
                    switch (key)
                    {
                        case ConsoleKey.UpArrow:
                            window.Index = (window.Index - 1 + choices.Count) % choices.Count;
                            break;
                        case ConsoleKey.DownArrow:
                            window.Index = (window.Index + 1) % choices.Count;
                            break;
                        case ConsoleKey.Home:
                            window.Index = 0;
                            break;
                        case ConsoleKey.End:
                            window.Index = choices.Count - 1;
                            break;
                        case ConsoleKey.PageUp:
                            window.Index = Math.Max(0, window.Index - pageSize);
                            break;
                        case ConsoleKey.PageDown:
                            window.Index = Math.Min(choices.Count - 1, window.Index + pageSize);
                            break;
                        case ConsoleKey.LeftArrow:
                        case ConsoleKey.Escape:
                            return; // result stays -1 (back)
                        case ConsoleKey.RightArrow:
                        case ConsoleKey.Enter:
                            window.Result = window.Index;
                            return;
                    }

                    window.Offset = ScrollToKeepVisible(window.Index, window.Offset, choices.Count, pageSize);
                    ctx.UpdateTarget(RenderSingle(window, choices, pageSize));
                    ctx.Refresh();
                }
            });

            // End the frame's last line, then leave one blank line of breathing room
            // so the next screen does not glue itself under the menu.
            AnsiConsole.WriteLine();
            AnsiConsole.WriteLine();
            return window.Result;
        }
        finally
        {
            AnsiConsole.Cursor.Show();
        }
    }

    /// <summary>Shows a multi-choice menu (Space toggles, A toggles all, Enter/Right
    /// confirms). Returns the chosen indices, or null when the user goes back with
    /// Esc/Left.</summary>
    public static IReadOnlyList<int>? SelectMany(string title, IReadOnlyList<string> choices, int pageSize = 10)
    {
        if (choices.Count == 0)
        {
            return null;
        }

        if (!IsInteractive())
        {
            return FallbackSelectMany(title, choices, pageSize);
        }

        pageSize = Math.Clamp(pageSize, 1, choices.Count);
        var window = new WindowState();
        var checkedItems = new HashSet<int>();
        AnsiConsole.Cursor.Hide();
        try
        {
            AnsiConsole.MarkupLine(title);
            AnsiConsole.MarkupLine(HintMulti());
            AnsiConsole.Live(RenderMulti(window, choices, checkedItems, pageSize)).Start(ctx =>
            {
                ctx.Refresh();
                while (true)
                {
                    var info = Console.ReadKey(intercept: true);
                    switch (info.Key)
                    {
                        case ConsoleKey.UpArrow:
                            window.Index = (window.Index - 1 + choices.Count) % choices.Count;
                            break;
                        case ConsoleKey.DownArrow:
                            window.Index = (window.Index + 1) % choices.Count;
                            break;
                        case ConsoleKey.Home:
                            window.Index = 0;
                            break;
                        case ConsoleKey.End:
                            window.Index = choices.Count - 1;
                            break;
                        case ConsoleKey.PageUp:
                            window.Index = Math.Max(0, window.Index - pageSize);
                            break;
                        case ConsoleKey.PageDown:
                            window.Index = Math.Min(choices.Count - 1, window.Index + pageSize);
                            break;
                        case ConsoleKey.Spacebar:
                            _ = checkedItems.Contains(window.Index)
                                ? checkedItems.Remove(window.Index)
                                : checkedItems.Add(window.Index);
                            break;
                        case ConsoleKey.A when char.ToLowerInvariant(info.KeyChar) == 'a':
                            if (checkedItems.Count == choices.Count)
                            {
                                checkedItems.Clear();
                            }
                            else
                            {
                                checkedItems.UnionWith(Enumerable.Range(0, choices.Count));
                            }

                            break;
                        case ConsoleKey.LeftArrow:
                        case ConsoleKey.Escape:
                            return; // result stays null (back)
                        case ConsoleKey.RightArrow:
                        case ConsoleKey.Enter:
                            window.MultiResult = checkedItems.OrderBy(i => i).ToList();
                            return;
                    }

                    window.Offset = ScrollToKeepVisible(window.Index, window.Offset, choices.Count, pageSize);
                    ctx.UpdateTarget(RenderMulti(window, choices, checkedItems, pageSize));
                    ctx.Refresh();
                }
            });

            if (window.MultiResult is null)
            {
                AnsiConsole.WriteLine();
                AnsiConsole.WriteLine();
                return null;
            }

            AnsiConsole.WriteLine();
            AnsiConsole.WriteLine();
            return window.MultiResult;
        }
        finally
        {
            AnsiConsole.Cursor.Show();
        }
    }

    /// <summary>Keeps the highlighted row inside the [offset, offset+pageSize) window.
    /// Pure so it can be unit-tested.</summary>
    public static int ScrollToKeepVisible(int index, int offset, int count, int pageSize)
    {
        int next;
        if (index < offset)
        {
            next = index;
        }
        else if (index >= offset + pageSize)
        {
            next = index - pageSize + 1;
        }
        else
        {
            next = offset;
        }

        return Math.Clamp(next, 0, Math.Max(0, count - pageSize));
    }

    private static IRenderable RenderSingle(WindowState window, IReadOnlyList<string> choices, int pageSize)
    {
        List<IRenderable> rows = [];
        for (var i = window.Offset; i < Math.Min(window.Offset + pageSize, choices.Count); i++)
        {
            rows.Add(i == window.Index
                ? new Markup($"[cyan]›[/] {choices[i]}", SelectedRow)
                : new Markup($"  {choices[i]}"));
        }

        return new Rows(rows);
    }

    private static IRenderable RenderMulti(
        WindowState window,
        IReadOnlyList<string> choices,
        HashSet<int> checkedItems,
        int pageSize)
    {
        List<IRenderable> rows = [];
        for (var i = window.Offset; i < Math.Min(window.Offset + pageSize, choices.Count); i++)
        {
            var marker = checkedItems.Contains(i) ? "[green]✔[/] " : "[grey]○[/] ";
            rows.Add(i == window.Index
                ? new Markup($"[cyan]›[/] {marker}{choices[i]}", SelectedRow)
                : new Markup($"  {marker}{choices[i]}"));
        }

        return new Rows(rows);
    }

    /// <summary>Highlight for the focused row: bold + underline, no background fill,
    /// so markup colors inside items (greys, channels, durations) stay readable.</summary>
    private static readonly Style SelectedRow = new(decoration: Decoration.Bold | Decoration.Underline);

    private static bool IsInteractive() =>
        AnsiConsole.Profile.Capabilities.Interactive && !Console.IsInputRedirected;

    private static int FallbackSelect(string title, IReadOnlyList<string> choices, int pageSize)
    {
        var name = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title(title)
                .PageSize(pageSize)
                .AddChoices(choices));
        return FindIndex(choices, name);
    }

    private static IReadOnlyList<int>? FallbackSelectMany(string title, IReadOnlyList<string> choices, int pageSize)
    {
        var selected = AnsiConsole.Prompt(
            new MultiSelectionPrompt<string>()
                .Title(title)
                .PageSize(pageSize)
                .AddChoices(choices));
        return selected.Select(name => FindIndex(choices, name)).ToList();
    }

    private static int FindIndex(IReadOnlyList<string> choices, string value)
    {
        for (var i = 0; i < choices.Count; i++)
        {
            if (choices[i] == value)
            {
                return i;
            }
        }

        return -1;
    }

    private static string HintSingle() => S.T("nav.hintSingle");

    private static string HintMulti() => S.T("nav.hintMulti");

    /// <summary>Mutable cursor for the interactive loops; lives only during a menu.</summary>
    private sealed class WindowState
    {
        public int Index { get; set; }

        public int Offset { get; set; }

        public int Result { get; set; } = -1;

        public List<int>? MultiResult { get; set; }
    }
}
