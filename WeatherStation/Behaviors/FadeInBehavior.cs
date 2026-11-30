using System.ComponentModel;
using System.Diagnostics;
using WeatherStation.Helpers;

namespace WeatherStation.Behaviors;

// Fades an element in and slides it up slightly when it first appears, or when it becomes visible.
public class FadeInBehavior : Behavior<VisualElement>
{
    private VisualElement? _element;
    private int _version;

    public uint DurationMilliseconds { get; set; } = 350;
    public double OffsetY { get; set; } = 12;

    protected override void OnAttachedTo(VisualElement bindable)
    {
        base.OnAttachedTo(bindable);
        _element = bindable;
        bindable.Loaded += OnLoaded;
        bindable.PropertyChanged += OnElementPropertyChanged;
    }

    protected override void OnDetachingFrom(VisualElement bindable)
    {
        bindable.Loaded -= OnLoaded;
        bindable.PropertyChanged -= OnElementPropertyChanged;
        _version++; // stops any animation still running from touching the element
        _element = null;
        base.OnDetachingFrom(bindable);
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        if (_element?.IsVisible == true)
        {
            _ = PlayAsync();
        }
    }

    private void OnElementPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VisualElement.IsVisible)
            && _element is { IsVisible: true, IsLoaded: true })
        {
            _ = PlayAsync();
        }
    }

    private async Task PlayAsync()
    {
        var element = _element;
        if (element is null)
        {
            return;
        }

        var version = ++_version;

        try
        {
            if (!AnimationSettings.Enabled)
            {
                element.Opacity = 1;
                element.TranslationY = 0;
                return;
            }

            element.Opacity = 0;
            element.TranslationY = OffsetY;

            await Task.WhenAll(
                element.FadeToAsync(1, DurationMilliseconds, Easing.CubicOut),
                element.TranslateToAsync(0, 0, DurationMilliseconds, Easing.CubicOut));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Fade-in failed: {ex.Message}");
        }
        finally
        {
            // Whatever happened, never leave the element invisible.
            if (version == _version)
            {
                element.Opacity = 1;
                element.TranslationY = 0;
            }
        }
    }
}