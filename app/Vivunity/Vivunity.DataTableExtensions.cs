#pragma warning disable CS1591

using System.Runtime.CompilerServices;

public abstract class DataColumn<T>
{
    public string Header { get; }
    protected DataColumn(string header) => Header = header;

    public abstract void RenderCell(UIView view, T item);

    public static DataColumn<T> Text(string header, Func<T, string?> getValue)
        => new TextColumn<T>(header, getValue);

    public static DataColumn<T> Number(string header, Func<T, double> getValue, string? format = null)
        => new NumberColumn<T>(header, getValue, format);

    public static DataColumn<T> Badge(string header, Func<T, string> getLabel, Func<T, string>? getStyle = null)
        => new BadgeColumn<T>(header, getLabel, getStyle);

    public static DataColumn<T> Date(string header, Func<T, DateTimeOffset?> getValue, string? format = null)
        => new DateColumn<T>(header, getValue, format);

    public static DataColumn<T> Action(string header, Func<T, (string Label, Func<Task> OnClick)> getAction)
        => new ActionColumn<T>(header, getAction);

    public static DataColumn<T> Custom(string header, Action<UIView, T> render)
        => new CustomColumn<T>(header, render);
}

internal sealed class TextColumn<T>(string header, Func<T, string?> getValue) : DataColumn<T>(header)
{
    public override void RenderCell(UIView view, T item)
        => view.Text(["text-sm truncate"], getValue(item) ?? "");
}

internal sealed class NumberColumn<T>(string header, Func<T, double> getValue, string? format) : DataColumn<T>(header)
{
    public override void RenderCell(UIView view, T item)
        => view.Text(["text-sm text-right tabular-nums"], getValue(item).ToString(format ?? "F1"));
}

internal sealed class BadgeColumn<T>(string header, Func<T, string> getLabel, Func<T, string>? getStyle) : DataColumn<T>(header)
{
    public override void RenderCell(UIView view, T item)
    {
        var style = getStyle?.Invoke(item) ?? "bg-[--color-muted] text-[--color-muted-foreground]";
        view.Box([$"px-2 py-0.5 rounded text-xs font-medium w-fit {style}"],
            content: v => v.Text(text: getLabel(item)));
    }
}

internal sealed class DateColumn<T>(string header, Func<T, DateTimeOffset?> getValue, string? format) : DataColumn<T>(header)
{
    public override void RenderCell(UIView view, T item)
    {
        var val = getValue(item);
        view.Text(["text-xs text-[--color-muted-foreground]"], val?.ToString(format ?? "MMM dd, yyyy") ?? "\u2014");
    }
}

internal sealed class ActionColumn<T>(string header, Func<T, (string Label, Func<Task> OnClick)> getAction) : DataColumn<T>(header)
{
    public override void RenderCell(UIView view, T item)
    {
        var (label, onClick) = getAction(item);
        view.Button(["text-xs text-[--color-primary] hover:underline"], label, onClick: async () => await onClick());
    }
}

internal sealed class CustomColumn<T>(string header, Action<UIView, T> render) : DataColumn<T>(header)
{
    public override void RenderCell(UIView view, T item) => render(view, item);
}

public static class DataTableExtensions
{
    public static void DataTable<T>(
        this UIView view,
        IReadOnlyList<T> data,
        IReadOnlyList<DataColumn<T>> columns,
        string? emptyText = null,
        string[]? style = null,
        string[]? headerStyle = null,
        string[]? rowStyle = null,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        if (data.Count == 0 && emptyText != null)
        {
            view.Box(["py-8 text-center"], content: v =>
                v.Text(["text-sm text-[--color-muted-foreground]"], emptyText));
            return;
        }

        var colCount = columns.Count;
        var gridCols = $"grid-cols-{Math.Min(colCount, 12)}";

        view.Column(style ?? ["border border-[--color-border] rounded-lg overflow-hidden"], content: view =>
        {
            view.Box([$"grid {gridCols} gap-3 px-4 py-2 bg-[--color-muted]/50 border-b border-[--color-border]"], content: view =>
            {
                foreach (var col in columns)
                {
                    view.Text(headerStyle ?? ["text-xs font-medium text-[--color-muted-foreground] uppercase tracking-wider"], col.Header);
                }
            });

            foreach (var item in data)
            {
                view.Box([$"grid {gridCols} gap-3 px-4 py-3 border-b border-[--color-border] last:border-0 items-center"], content: view =>
                {
                    foreach (var col in columns)
                    {
                        col.RenderCell(view, item);
                    }
                });
            }
        });
    }
}
