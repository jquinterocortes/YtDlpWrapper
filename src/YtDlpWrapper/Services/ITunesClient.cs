using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using YtDlpWrapper.Models;

namespace YtDlpWrapper.Services;

/// <summary>Talks to a running iTunes for Windows through its COM automation
/// interface using late binding (IDispatch) — the same protocol as the
/// iTunesMatchTagger project — so no COM reference or interop assembly is
/// needed at build time. COM is touched on a dedicated STA thread because a
/// console app's main thread is MTA.</summary>
[SupportedOSPlatform("windows")]
public sealed class ITunesClient : IDisposable
{
    public const string ProgId = "iTunes.Application";

    private object? _application;

    /// <summary>Connects to (or starts) iTunes and returns its application object.</summary>
    private dynamic Application =>
        _application ??= Activator.CreateInstance(Type.GetTypeFromProgID(ProgId, throwOnError: true)!)!;

    /// <summary>Reads the tracks currently selected in iTunes (one or many) as song
    /// requests. iCloud-only tracks still expose Name/Artist even without Location.</summary>
    public IReadOnlyList<SongRequest> GetSelectedSongs() => Sta(() =>
    {
        List<SongRequest> songs = [];
        dynamic selection = Application.SelectedTracks;
        if (selection is null)
        {
            return songs;
        }

        var count = (int)selection.Count;
        for (var i = 1; i <= count; i++) // COM collections are 1-based
        {
            dynamic track = selection[i];
            songs.Add(new SongRequest
            {
                Title = LateGetString(() => track.Name),
                Artist = LateGetString(() => track.Artist),
                Origin = "iTunes",
            });
        }

        return songs;
    });

    public void Dispose()
    {
        if (_application is not null)
        {
            try
            {
                Marshal.FinalReleaseComObject(_application);
            }
            catch (ArgumentException)
            {
                // Already released.
            }

            _application = null;
        }
    }

    private static string LateGetString(Func<dynamic> read)
    {
        try
        {
            return ((string?)read())?.Trim() ?? string.Empty;
        }
        catch (Exception ex) when (ex is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            return string.Empty;
        }
    }

    /// <summary>Runs <paramref name="func"/> on a dedicated STA thread so the iTunes
    /// COM object lives in a single-threaded apartment.</summary>
    private static T Sta<T>(Func<T> func)
    {
        T? result = default;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = func();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error is not null)
        {
            throw error;
        }

        return result!;
    }
}
