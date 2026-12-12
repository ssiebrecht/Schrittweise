using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Schrittweise.Web.Components;

/// <summary>One editable row of the step list. The key stays stable while rows move.</summary>
public sealed class StepEditorItem
{
    public Guid Key { get; } = Guid.NewGuid();

    /// <summary>The id of an existing step, so its progress for today survives editing.</summary>
    public Guid? Id { get; init; }

    public string Title { get; set; } = "";

    public string MinutesText { get; set; } = "";

    public static StepEditorItem From(StepInput step) => new()
    {
        Id = step.Id,
        Title = step.Title,
        MinutesText = step.Minutes?.ToString(CultureInfo.InvariantCulture) ?? "",
    };

    public StepInput ToInput(bool withMinutes) => new(
        Id,
        Title.Trim(),
        withMinutes && int.TryParse(MinutesText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) ? minutes : null);
}

/// <summary>
/// The list of steps in the forms: drag the handle (mouse) or use the arrow keys on it
/// (keyboard) to change the order; add and remove rows.
/// </summary>
public partial class StepListEditor
{
    private readonly string _labelId = $"steps-label-{Guid.NewGuid():N}";
    private readonly string _moveHintId = $"steps-hint-{Guid.NewGuid():N}";
    private readonly Dictionary<Guid, ElementReference> _titleInputs = [];
    private readonly Dictionary<Guid, ElementReference> _handles = [];
    private Guid? _draggedKey;
    private Guid? _focusAfterRender;
    private Guid? _focusHandleAfterRender;
    private string _announcement = "";

    [Parameter, EditorRequired]
    public List<StepEditorItem> Items { get; set; } = [];

    /// <summary>Called after rows were added, removed or moved.</summary>
    [Parameter]
    public EventCallback ItemsChanged { get; set; }

    [Parameter]
    public bool ShowMinutes { get; set; }

    [Parameter]
    public string? Error { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusAfterRender is { } key && _titleInputs.TryGetValue(key, out var input))
        {
            _focusAfterRender = null;
            await input.FocusAsync();
        }

        // Moving a row re-inserts it in the page, which drops the keyboard focus: put it back.
        if (_focusHandleAfterRender is { } handleKey && _handles.TryGetValue(handleKey, out var handle))
        {
            _focusHandleAfterRender = null;
            await handle.FocusAsync();
        }
    }

    private async Task AddAsync()
    {
        var item = new StepEditorItem();
        Items.Add(item);
        _focusAfterRender = item.Key;
        await ItemsChanged.InvokeAsync();
    }

    private async Task RemoveAsync(StepEditorItem item)
    {
        var index = Items.IndexOf(item);
        Items.Remove(item);
        _titleInputs.Remove(item.Key);
        _handles.Remove(item.Key);
        if (Items.Count == 0)
        {
            Items.Add(new StepEditorItem());
        }

        _focusAfterRender = Items[Math.Min(index, Items.Count - 1)].Key;
        _announcement = $"Schritt {index + 1} entfernt.";
        await ItemsChanged.InvokeAsync();
    }

    private void StartDrag(StepEditorItem item) => _draggedKey = item.Key;

    private void DragOver(StepEditorItem target)
    {
        if (_draggedKey is not { } key || key == target.Key)
        {
            return;
        }

        var dragged = Items.First(i => i.Key == key);
        var to = Items.IndexOf(target);
        Items.Remove(dragged);
        Items.Insert(to, dragged);
    }

    private async Task EndDrag()
    {
        if (_draggedKey is null)
        {
            return;
        }

        _draggedKey = null;
        await ItemsChanged.InvokeAsync();
    }

    private async Task MoveWithKeyboard(KeyboardEventArgs e, StepEditorItem item)
    {
        var offset = e.Key switch
        {
            "ArrowUp" => -1,
            "ArrowDown" => 1,
            _ => 0,
        };

        if (offset == 0)
        {
            return;
        }

        var from = Items.IndexOf(item);
        var to = from + offset;
        if (to < 0 || to >= Items.Count)
        {
            return;
        }

        Items.RemoveAt(from);
        Items.Insert(to, item);
        _focusHandleAfterRender = item.Key;
        _announcement = $"„{(string.IsNullOrWhiteSpace(item.Title) ? "Leerer Schritt" : item.Title)}“ ist jetzt Schritt {to + 1} von {Items.Count}.";
        await ItemsChanged.InvokeAsync();
    }
}
