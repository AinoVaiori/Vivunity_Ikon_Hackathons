#pragma warning disable CS1591

using System.Runtime.CompilerServices;

public static class FieldExtensions
{
    private static readonly string[] LabelStyle = ["text-xs font-medium text-[--color-muted-foreground]"];
    private static readonly string[] InputStyle = ["px-3 py-2 border border-[--color-border] rounded-md text-sm bg-[--color-background]"];
    private static readonly string[] WrapperStyle = ["gap-1.5"];

    public static void Field(
        this UIView view,
        string label,
        string? value = null,
        string? placeholder = null,
        Func<string, Task>? onValueChange = null,
        bool? disabled = null,
        string[]? style = null,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        view.Column(style ?? WrapperStyle, content: view =>
        {
            view.Text(LabelStyle, label);
            view.TextField(InputStyle, value: value, placeholder: placeholder,
                onValueChange: onValueChange, disabled: disabled);
        });
    }

    public static void FieldArea(
        this UIView view,
        string label,
        string? value = null,
        string? placeholder = null,
        Func<string, Task>? onValueChange = null,
        bool? disabled = null,
        string[]? style = null,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        view.Column(style ?? WrapperStyle, content: view =>
        {
            view.Text(LabelStyle, label);
            view.TextArea(InputStyle, value: value, placeholder: placeholder,
                onValueChange: onValueChange, disabled: disabled);
        });
    }

    public static void FieldNumber(
        this UIView view,
        string label,
        int value,
        Func<int, Task>? onValueChange = null,
        bool? disabled = null,
        string[]? style = null,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        view.Column(style ?? WrapperStyle, content: view =>
        {
            view.Text(LabelStyle, label);
            view.TextField(InputStyle, value: value.ToString(),
                onValueChange: onValueChange != null
                    ? async text => { if (int.TryParse(text, out var n)) { await onValueChange(n); } }
                    : null,
                disabled: disabled);
        });
    }

    public static void FieldDouble(
        this UIView view,
        string label,
        double value,
        string? format = null,
        Func<double, Task>? onValueChange = null,
        bool? disabled = null,
        string[]? style = null,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        view.Column(style ?? WrapperStyle, content: view =>
        {
            view.Text(LabelStyle, label);
            view.TextField(InputStyle, value: value.ToString(format ?? "F1"),
                onValueChange: onValueChange != null
                    ? async text => { if (double.TryParse(text, out var d)) { await onValueChange(d); } }
                    : null,
                disabled: disabled);
        });
    }

    public static void FieldToggle(
        this UIView view,
        string label,
        bool @checked,
        Func<bool, Task>? onCheckedChange = null,
        bool? disabled = null,
        string[]? style = null,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        view.Row(style ?? ["items-center gap-3"], content: view =>
        {
            view.Switch([@"w-9 h-5 rounded-full relative inline-flex items-center",
                @checked ? "bg-[--color-primary]" : "bg-[--color-muted]"],
                isChecked: @checked, onCheckedChange: onCheckedChange, disabled: disabled);
            view.Text(["text-sm"], label);
        });
    }

    public static void FieldSelect(
        this UIView view,
        string label,
        string? value,
        IReadOnlyList<string> options,
        Func<string?, Task>? onValueChange = null,
        string? placeholder = null,
        bool? disabled = null,
        string[]? style = null,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        view.Column(style ?? WrapperStyle, content: view =>
        {
            view.Text(LabelStyle, label);
            view.Select(
                options: options.Select(o => new SelectOption(o, o)).ToList(),
                value: value,
                placeholder: placeholder ?? $"Select {label.ToLowerInvariant()}",
                onValueChange: onValueChange,
                disabled: disabled,
                triggerStyle: InputStyle);
        });
    }

    public static void FieldCheckbox(
        this UIView view,
        string label,
        bool @checked,
        Func<bool, Task>? onCheckedChange = null,
        bool? disabled = null,
        string[]? style = null,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        view.Row(style ?? ["items-center gap-2"], content: view =>
        {
            view.Checkbox(isChecked: @checked, onCheckedChange: onCheckedChange, disabled: disabled);
            view.Text(["text-sm"], label);
        });
    }
}
