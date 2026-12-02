namespace Solly.UI.Core;

/// <summary>Passed to <c>SStep.OnValidate</c>; set <see cref="IsValid"/> to false to stay on the step.</summary>
public sealed class StepValidateArgs
{
    public bool IsValid { get; set; } = true;
}
