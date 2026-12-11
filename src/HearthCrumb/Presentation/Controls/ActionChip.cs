using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Uno.Toolkit.UI;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// A Toolkit <see cref="Chip"/> used as an action (assist chip), not a filter: it never stays checked and is
/// announced as a button with the Invoke pattern instead of a toggle (NFR-A11Y; DV-09, caught in I1 with the App MCP).
/// </summary>
public partial class ActionChip : Chip
{
    public ActionChip() => DefaultStyleKey = typeof(Chip);

    /// <summary>Assist chips act; they do not hold a checked state.</summary>
    protected override void OnToggle() { }

    protected override AutomationPeer OnCreateAutomationPeer() => new ActionChipAutomationPeer(this);

    private sealed partial class ActionChipAutomationPeer(ActionChip owner) : ToggleButtonAutomationPeer(owner), IInvokeProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

        protected override string GetClassNameCore() => nameof(ActionChip);

        protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
        {
            PatternInterface.Invoke => this,
            PatternInterface.Toggle => null,
            _ => base.GetPatternCore(patternInterface),
        };

        // ToggleButtonAutomationPeer.Toggle() runs the owner's click path (Click, Command, Navigation.Request);
        // OnToggle above keeps the visual state unchecked.
        public void Invoke() => Toggle();
    }
}
