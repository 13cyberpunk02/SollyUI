using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Solly.UI.Components;

namespace Solly.UI.Core;

/// <summary>
/// Base for value-editing components. Supports <c>@bind-Value</c> both inside and outside an
/// <see cref="EditForm"/>: when a cascading <see cref="EditContext"/> and a
/// <see cref="ValueExpression"/> are present, changes are reported for validation.
/// </summary>
public abstract class SFieldBase<TValue> : SComponentBase, IDisposable
{
    private EditContext? _subscribedContext;

    [CascadingParameter] protected EditContext? EditContext { get; set; }

    [Parameter] public TValue? Value { get; set; }
    [Parameter] public EventCallback<TValue?> ValueChanged { get; set; }
    [Parameter] public Expression<Func<TValue?>>? ValueExpression { get; set; }

    [Parameter] public string? Label { get; set; }
    [Parameter] public string? Hint { get; set; }
    [Parameter] public bool Disabled { get; set; }

    /// <summary>Shows the required marker on the label. Validation rules come from the model.</summary>
    [Parameter] public bool Required { get; set; }

    /// <summary>The validated field, when a <see cref="ValueExpression"/> is available.</summary>
    protected FieldIdentifier? Field { get; private set; }

    /// <summary>True when an EditContext and a ValueExpression are both available.</summary>
    protected bool IsValidated => EditContext is not null && Field is not null;

    /// <summary>"modified valid" / "invalid" etc., from the EditContext's FieldCssClassProvider.</summary>
    protected string? ValidationClass => IsValidated ? EditContext!.FieldCssClass(Field!.Value) : null;

    public override Task SetParametersAsync(ParameterView parameters)
    {
        parameters.SetParameterProperties(this);

        Field = ValueExpression is null ? null : FieldIdentifier.Create(ValueExpression);

        if (!ReferenceEquals(EditContext, _subscribedContext))
        {
            Unsubscribe();
            _subscribedContext = EditContext;
            if (_subscribedContext is not null)
                _subscribedContext.OnValidationStateChanged += OnValidationStateChanged;
        }

        return base.SetParametersAsync(ParameterView.Empty);
    }

    /// <summary>Updates the value, raises <see cref="ValueChanged"/> and notifies validation.</summary>
    protected async Task SetValueAsync(TValue? value)
    {
        if (EqualityComparer<TValue?>.Default.Equals(value, Value)) return;

        Value = value;
        await ValueChanged.InvokeAsync(value);
        NotifyFieldChanged();
    }

    /// <summary>Tells the EditContext the field changed.</summary>
    protected void NotifyFieldChanged()
    {
        if (IsValidated) EditContext!.NotifyFieldChanged(Field!.Value);
    }

    /// <summary>Id of the rendered label element.</summary>
    protected string LabelId => $"{Uid}-label";

    /// <summary>
    /// For controls that are not native form fields (comboboxes, sliders): <c>aria-labelledby</c>
    /// pointing at the label, since <c>&lt;label for&gt;</c> only names native inputs.
    /// </summary>
    protected string? LabelledBy => string.IsNullOrEmpty(Label) ? null : LabelId;

    /// <summary>Renders the field label, if <see cref="Label"/> is set.</summary>
    protected RenderFragment RenderLabel(string? forId = null) => builder =>
    {
        if (string.IsNullOrEmpty(Label)) return;
        builder.OpenComponent<SLabel>(0);
        builder.AddComponentParameter(1, nameof(SLabel.For), forId);
        builder.AddComponentParameter(2, nameof(SLabel.Required), Required);
        builder.AddComponentParameter(3, nameof(SLabel.ChildContent), (RenderFragment)(b => b.AddContent(0, Label)));
        builder.AddComponentParameter(4, "id", LabelId);
        builder.CloseComponent();
    };

    /// <summary>Renders the hint and the validation message shown below the control.</summary>
    protected RenderFragment RenderFooter() => builder =>
    {
        if (!string.IsNullOrEmpty(Hint))
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "s-hint");
            builder.AddContent(2, Hint);
            builder.CloseElement();
        }

        RenderValidation(builder);
    };

    /// <summary>Renders only the validation message (for components that place the hint themselves).</summary>
    protected RenderFragment RenderValidationMessage() => RenderValidation;

    private void RenderValidation(RenderTreeBuilder builder)
    {
        if (!IsValidated) return;
        builder.OpenComponent<ValidationMessage<TValue?>>(10);
        builder.AddComponentParameter(11, nameof(ValidationMessage<TValue>.For), ValueExpression);
        builder.AddAttribute(12, "class", "s-error");
        builder.CloseComponent();
    }

    private void OnValidationStateChanged(object? sender, ValidationStateChangedEventArgs e) =>
        _ = InvokeAsync(StateHasChanged);

    private void Unsubscribe()
    {
        if (_subscribedContext is not null)
            _subscribedContext.OnValidationStateChanged -= OnValidationStateChanged;
        _subscribedContext = null;
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing) Unsubscribe();
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
