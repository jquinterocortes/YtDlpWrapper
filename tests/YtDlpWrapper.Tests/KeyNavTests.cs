using YtDlpWrapper.Ui;

namespace YtDlpWrapper.Tests;

public class KeyNavTests
{
    [Fact]
    public void Scroll_stays_put_inside_the_window()
    {
        Assert.Equal(0, KeyNav.ScrollToKeepVisible(index: 0, offset: 0, count: 10, pageSize: 5));
        Assert.Equal(0, KeyNav.ScrollToKeepVisible(index: 4, offset: 0, count: 10, pageSize: 5));
        Assert.Equal(2, KeyNav.ScrollToKeepVisible(index: 3, offset: 2, count: 10, pageSize: 5));
    }

    [Fact]
    public void Scroll_moves_up_when_cursor_goes_above_the_window()
    {
        Assert.Equal(1, KeyNav.ScrollToKeepVisible(index: 1, offset: 2, count: 10, pageSize: 5));
        Assert.Equal(0, KeyNav.ScrollToKeepVisible(index: 0, offset: 2, count: 10, pageSize: 5));
    }

    [Fact]
    public void Scroll_moves_down_when_cursor_goes_below_the_window()
    {
        Assert.Equal(1, KeyNav.ScrollToKeepVisible(index: 5, offset: 0, count: 10, pageSize: 5));
        Assert.Equal(5, KeyNav.ScrollToKeepVisible(index: 9, offset: 0, count: 10, pageSize: 5));
    }

    [Fact]
    public void Scroll_clamps_offset_when_window_is_bigger_than_the_list()
    {
        Assert.Equal(0, KeyNav.ScrollToKeepVisible(index: 1, offset: 0, count: 2, pageSize: 5));
        Assert.Equal(0, KeyNav.ScrollToKeepVisible(index: 1, offset: 4, count: 2, pageSize: 5));
    }
}
