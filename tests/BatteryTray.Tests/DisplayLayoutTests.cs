using System.Drawing;

namespace BatteryTray.Tests;

public sealed class DisplayLayoutTests
{
    public static IEnumerable<object[]> Screens()
    {
        foreach (var (w, h) in new[] { (1024, 600), (1280, 800), (1920, 1200) })
        foreach (var (width, height) in new[] { (w, h), (h, w) })
        for (int scale = 100; scale <= 250; scale += 25)
        for (int mode = 0; mode < 3; mode++)
            yield return [width, height, scale, mode];
    }

    [Theory]
    [MemberData(nameof(Screens))]
    public void WindowFitsWorkArea(int width, int height, int scale, int mode)
    {
        var dpi = scale * 96 / 100;
        var area = new Size(width, height - 48 * scale / 100);
        var size = DisplayLayout.WindowSize(area, dpi);
        Assert.InRange(size.Width, 1, area.Width);
        Assert.InRange(size.Height, 1, area.Height);
        Assert.Equal(size.Width * 100 < 840 * scale, DisplayLayout.SinglePane(size.Width, dpi));
        Assert.Equal(mode != 1, DisplayLayout.IsTouch((DisplayMode)mode, true));
        Assert.Equal(mode == 2, DisplayLayout.IsTouch((DisplayMode)mode, false));
    }

    [Fact]
    public void SplitRequiresRoomForBothPanes()
    {
        Assert.True(DisplayLayout.SinglePane(1259, 144));
        Assert.False(DisplayLayout.SinglePane(1260, 144));
    }
}
