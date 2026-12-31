using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace QBMidicon.Utilities;

public readonly record struct WindowFitResult(
    double Width,
    double Height,
    double MinWidth,
    double MinHeight,
    PixelPoint Position);

public static class WindowBoundsHelper
{
    public const double DefaultFrameWidthDip = 16;
    public const double DefaultFrameHeightDip = 40;
    private const double AbsoluteMinSizeDip = 200;

    public static WindowFitResult FitToWorkingArea(
        double desiredWidth,
        double desiredHeight,
        double minWidth,
        double minHeight,
        PixelRect workingArea,
        double scaling,
        PixelPoint? desiredPosition = null,
        double frameWidthDip = DefaultFrameWidthDip,
        double frameHeightDip = DefaultFrameHeightDip)
    {
        var effectiveScaling = scaling > 0 && double.IsFinite(scaling) ? scaling : 1.0;
        var safeFrameW = frameWidthDip >= 0 && double.IsFinite(frameWidthDip) ? frameWidthDip : DefaultFrameWidthDip;
        var safeFrameH = frameHeightDip >= 0 && double.IsFinite(frameHeightDip) ? frameHeightDip : DefaultFrameHeightDip;

        var workWidthDip = workingArea.Width / effectiveScaling;
        var workHeightDip = workingArea.Height / effectiveScaling;

        var maxClientWidth = Math.Max(AbsoluteMinSizeDip, Math.Floor(workWidthDip - safeFrameW));
        var maxClientHeight = Math.Max(AbsoluteMinSizeDip, Math.Floor(workHeightDip - safeFrameH));

        var effectiveMinWidth = minWidth > 0 ? Math.Min(minWidth, maxClientWidth) : 0;
        var effectiveMinHeight = minHeight > 0 ? Math.Min(minHeight, maxClientHeight) : 0;

        var fittedWidth = Math.Min(desiredWidth, maxClientWidth);
        var fittedHeight = Math.Min(desiredHeight, maxClientHeight);

        if (effectiveMinWidth > 0 && fittedWidth < effectiveMinWidth)
        {
            fittedWidth = effectiveMinWidth;
        }

        if (effectiveMinHeight > 0 && fittedHeight < effectiveMinHeight)
        {
            fittedHeight = effectiveMinHeight;
        }

        var outerWidthPx = (int)Math.Ceiling((fittedWidth + safeFrameW) * effectiveScaling);
        var outerHeightPx = (int)Math.Ceiling((fittedHeight + safeFrameH) * effectiveScaling);

        var defaultX = workingArea.X + Math.Max(0, (workingArea.Width - outerWidthPx) / 2);
        var defaultY = workingArea.Y + Math.Max(0, (workingArea.Height - outerHeightPx) / 2);

        var baseX = desiredPosition?.X ?? defaultX;
        var baseY = desiredPosition?.Y ?? defaultY;

        var maxX = Math.Max(workingArea.X, workingArea.Right - outerWidthPx);
        var maxY = Math.Max(workingArea.Y, workingArea.Bottom - outerHeightPx);

        var clampedX = Math.Clamp(baseX, workingArea.X, maxX);
        var clampedY = Math.Clamp(baseY, workingArea.Y, maxY);

        return new WindowFitResult(
            fittedWidth,
            fittedHeight,
            effectiveMinWidth,
            effectiveMinHeight,
            new PixelPoint(clampedX, clampedY));
    }

    public static void ApplyToWindow(Window window)
    {
        if (window == null || window.WindowState == WindowState.Maximized || window.WindowState == WindowState.FullScreen)
        {
            return;
        }

        var screen = ResolveTargetScreen(window);
        if (screen == null || screen.WorkingArea.Width <= 0 || screen.WorkingArea.Height <= 0)
        {
            return;
        }

        var scaling = screen.Scaling > 0 ? screen.Scaling : (window.RenderScaling > 0 ? window.RenderScaling : 1.0);
        var desiredWidth = double.IsNaN(window.Width) || window.Width <= 0 ? window.Bounds.Width : window.Width;
        var desiredHeight = double.IsNaN(window.Height) || window.Height <= 0 ? window.Bounds.Height : window.Height;
        if (desiredWidth <= 0 || desiredHeight <= 0)
        {
            return;
        }

        var frameWidthDip = DefaultFrameWidthDip;
        var frameHeightDip = DefaultFrameHeightDip;
        if (window.FrameSize is Size frameSize && window.ClientSize.Width > 0 && window.ClientSize.Height > 0)
        {
            var measuredW = frameSize.Width - window.ClientSize.Width;
            var measuredH = frameSize.Height - window.ClientSize.Height;
            if (measuredW >= 0 && measuredW <= 64)
            {
                frameWidthDip = Math.Max(measuredW, 8);
            }

            if (measuredH >= 0 && measuredH <= 120)
            {
                frameHeightDip = Math.Max(measuredH, 24);
            }
        }

        PixelPoint? desiredPosition = null;
        if (window.Owner is Window owner && owner.ClientSize.Width > 0 && owner.ClientSize.Height > 0)
        {
            var ownerScaling = owner.RenderScaling > 0 ? owner.RenderScaling : scaling;
            var ownerOuterW = (int)Math.Round((owner.FrameSize?.Width ?? (owner.ClientSize.Width + frameWidthDip)) * ownerScaling);
            var ownerOuterH = (int)Math.Round((owner.FrameSize?.Height ?? (owner.ClientSize.Height + frameHeightDip)) * ownerScaling);
            var targetOuterW = (int)Math.Ceiling((Math.Min(desiredWidth, screen.WorkingArea.Width / scaling) + frameWidthDip) * scaling);
            var targetOuterH = (int)Math.Ceiling((Math.Min(desiredHeight, screen.WorkingArea.Height / scaling) + frameHeightDip) * scaling);
            desiredPosition = new PixelPoint(
                owner.Position.X + (ownerOuterW - targetOuterW) / 2,
                owner.Position.Y + (ownerOuterH - targetOuterH) / 2);
        }

        var fitted = FitToWorkingArea(
            desiredWidth,
            desiredHeight,
            window.MinWidth,
            window.MinHeight,
            screen.WorkingArea,
            scaling,
            desiredPosition,
            frameWidthDip,
            frameHeightDip);

        if (window.MinWidth > 0 && fitted.MinWidth < window.MinWidth)
        {
            window.MinWidth = fitted.MinWidth;
        }

        if (window.MinHeight > 0 && fitted.MinHeight < window.MinHeight)
        {
            window.MinHeight = fitted.MinHeight;
        }

        if (Math.Abs(window.Width - fitted.Width) > 0.5)
        {
            window.Width = fitted.Width;
        }

        if (Math.Abs(window.Height - fitted.Height) > 0.5)
        {
            window.Height = fitted.Height;
        }

        window.Position = fitted.Position;
    }

    private static Screen ResolveTargetScreen(Window window)
    {
        var screens = window.Screens;
        if (screens == null)
        {
            return null;
        }

        if (window.Owner is Window owner)
        {
            var ownerScreen = screens.ScreenFromWindow(owner);
            if (ownerScreen != null)
            {
                return ownerScreen;
            }
        }

        return screens.ScreenFromWindow(window) ?? screens.Primary;
    }
}
