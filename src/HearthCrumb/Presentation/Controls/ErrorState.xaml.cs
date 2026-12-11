using System.Windows.Input;

namespace HearthCrumb.Presentation.Controls;

/// <summary>Error with a retry action. Title and Message override the localized defaults (F027).</summary>
public sealed partial class ErrorState : UserControl
{
    public static readonly DependencyProperty RetryCommandProperty =
        DependencyProperty.Register(nameof(RetryCommand), typeof(ICommand), typeof(ErrorState), new PropertyMetadata(null));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ErrorState),
            new PropertyMetadata(null, (d, e) => ((ErrorState)d).Override(((ErrorState)d).TitleText, e.NewValue)));

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string), typeof(ErrorState),
            new PropertyMetadata(null, (d, e) => ((ErrorState)d).Override(((ErrorState)d).MessageText, e.NewValue)));

    public ErrorState() => InitializeComponent();

    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public string? Message { get => (string?)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }

    private void Override(TextBlock target, object? value)
    {
        if (value is string s && s.Length > 0) target.Text = s;
    }
}
