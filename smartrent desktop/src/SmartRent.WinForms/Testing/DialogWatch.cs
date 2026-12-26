using System.Runtime.InteropServices;
using System.Text;

namespace SmartRent.WinForms;

/// <summary>
/// Khi kiểm thử, hộp thông báo của Windows sẽ chờ mãi vì không có ai bấm. Lớp này ghi lại nội dung rồi tự đóng,
/// với hộp Có/Không thì trả lời Không.
/// </summary>
internal sealed class DialogWatch : IDisposable
{
    private delegate bool Visit(nint window, nint state);
    [DllImport("user32.dll")] private static extern bool EnumWindows(Visit visit, nint state);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(nint parent, Visit visit, nint state);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint window, StringBuilder text, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint window, StringBuilder text, int size);
    [DllImport("user32.dll")] private static extern bool PostMessage(nint window, int message, nint wParam, nint lParam);

    private readonly System.Threading.Timer timer;
    private readonly Action<string> report;
    private readonly HashSet<nint> seen = [];
    // Tiêu đề các hộp thông báo đã đóng, để bài kiểm tra vẫn biết khi hộp bị đóng trước lúc nó kịp nhìn thấy.
    private static readonly System.Collections.Concurrent.ConcurrentBag<string> closed = [];

    internal static int Closed(string title) => closed.Count(t => t == title);

    internal DialogWatch(Action<string> report)
    {
        this.report = report;
        timer = new(_ => Look(), null, 300, 300);
    }

    private static string Read(Func<nint, StringBuilder, int, int> read, nint window)
    {
        var text = new StringBuilder(2000);
        read(window, text, text.Capacity);
        return text.ToString();
    }

    private void Look()
    {
        lock (seen)
        {
            var open = new HashSet<nint>();
            EnumWindows((window, _) =>
            {
                GetWindowThreadProcessId(window, out var process);
                if (process != Environment.ProcessId || !IsWindowVisible(window) || Read(GetClassName, window) != "#32770") return true;
                var parts = new List<string> { Read(GetWindowText, window) };
                EnumChildWindows(window, (child, _) => { if (Read(GetClassName, child) == "Static") parts.Add(Read(GetWindowText, child)); return true; }, 0);
                open.Add(window);
                if (seen.Add(window))
                {
                    closed.Add(parts[0]);
                    report("HỘP THOẠI: " + string.Join(" | ", parts.Where(p => p.Length > 0)).ReplaceLineEndings(" / "));
                }
                foreach (int button in new[] { 7, 2, 1 }) PostMessage(window, 0x111, button, 0); // Không, Hủy, OK
                return true;
            }, 0);
            seen.IntersectWith(open); // Windows dùng lại mã cửa sổ đã đóng cho hộp sau.
        }
    }

    public void Dispose() => timer.Dispose();
}
