using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SentinelCore.Desktop;

public partial class MainWindow
{
    private bool startupVisualFinished;

    // Native, finite, decorative animation: never gates navigation or data collection.
    private void StartStartupVisual()
    {
        if (startupVisualFinished || closed) return;
        ApplyStartupAppearance();
        if (SystemParameters.HighContrast || !SystemParameters.ClientAreaAnimation) return;
        AnimateStartupPart(StartupUpper, -14, 0, 0, 400);
        AnimateStartupPart(StartupLower, 14, 0, 70, 400);
        AnimateStartupPart(StartupCore, 0, 0, 170, 280);
    }

    private static void AnimateStartupPart(UIElement part, double x, double y, int offset, int duration)
    {
        var shift = new TranslateTransform();
        part.RenderTransform = shift;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var start = TimeSpan.FromMilliseconds(offset);
        var span = new Duration(TimeSpan.FromMilliseconds(duration));
        var opacity = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        opacity.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        if (offset > 0) opacity.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(start)));
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(start + span.TimeSpan), ease));
        // Opacity is animated from the first frame; a delayed start must not flash a complete logo.
        part.BeginAnimation(OpacityProperty, opacity);
        shift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(x, 0, span)
        { BeginTime = start, FillBehavior = FillBehavior.Stop, EasingFunction = ease });
        shift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(y, 0, span)
        { BeginTime = start, FillBehavior = FillBehavior.Stop, EasingFunction = ease });
    }

    private void StopStartupMotion()
    {
        foreach (var part in new UIElement[] { StartupUpper, StartupLower, StartupCore })
        {
            part.BeginAnimation(OpacityProperty, null);
            if (part.RenderTransform is TranslateTransform shift)
            {
                shift.BeginAnimation(TranslateTransform.XProperty, null);
                shift.BeginAnimation(TranslateTransform.YProperty, null);
            }
            part.RenderTransform = Transform.Identity;
        }
    }

    private void ApplyStartupAppearance()
    {
        if (startupVisualFinished || closed) return;
        bool highContrast = SystemParameters.HighContrast;
        if (highContrast || !SystemParameters.ClientAreaAnimation) StopStartupMotion();
        StartupArtwork.Visibility = highContrast ? Visibility.Collapsed : Visibility.Visible;
        StartupAccent.Visibility = highContrast ? Visibility.Collapsed : Visibility.Visible;
        if (highContrast)
        {
            StartupSurface.SetResourceReference(System.Windows.Controls.Panel.BackgroundProperty, SystemColors.WindowBrushKey);
            StartupName.SetResourceReference(TextBlock.ForegroundProperty, SystemColors.WindowTextBrushKey);
            StartupStatus.SetResourceReference(TextBlock.ForegroundProperty, SystemColors.WindowTextBrushKey);
        }
        else
        {
            StartupSurface.Background = new SolidColorBrush(Color.FromRgb(9, 28, 43));
            StartupName.Foreground = new SolidColorBrush(Color.FromRgb(240, 250, 255));
            StartupStatus.Foreground = new SolidColorBrush(Color.FromRgb(157, 185, 201));
        }
    }

    private void FinishStartupVisual()
    {
        if (startupVisualFinished) return;
        startupVisualFinished = true;
        StopStartupMotion();
        StartupSurface.Visibility = Visibility.Collapsed;
    }
}
