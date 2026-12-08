using System.Globalization;
using ClinicQueue.Core;
using Microsoft.Maui.Controls.Shapes;

namespace ClinicQueue.App;

internal sealed class QueuePage : ContentPage
{
    private static readonly Color Canvas = Color.FromArgb("#EEF5F2");
    private static readonly Color White = Color.FromArgb("#FFFFFF");
    private static readonly Color Dark = Color.FromArgb("#123532");
    private static readonly Color Muted = Color.FromArgb("#47635F");
    private static readonly Color Teal = Color.FromArgb("#196356");
    private static readonly Color Mint = Color.FromArgb("#E2F5EC");
    private static readonly Color Amber = Color.FromArgb("#FFDFAC");
    private static readonly Color Outline = Color.FromArgb("#D2E2DC");
    private readonly QueueFile _file;
    private QueueState _state = new();
    private readonly Label _active = Text("", 46, White, true);
    private readonly Label _activeNote = Text("", 14, White);
    private readonly Label _waiting = Text("", 27, Dark, true);
    private readonly Label _completed = Text("", 27, Dark, true);
    private readonly Label _message = Text("", 14, Teal, true);
    private readonly Label _queueInfo = Text("", 14, Muted);
    private readonly VerticalStackLayout _tickets = new() { Spacing = 8 };
    private readonly VerticalStackLayout _history = new() { Spacing = 6 };
    private readonly Button _clear = ActionButton("بدء طابور جديد", White, Dark);
    private readonly Button _issue = ActionButton("إصدار تذكرة", Teal, White);
    private readonly Button _call = ActionButton("نداء التالي", Amber, Dark);
    private readonly Button _finish = ActionButton("إنهاء الحالية", Mint, Dark);
    private bool _loaded;

    public QueuePage(QueueFile file)
    {
        _file = file;
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Canvas;
        Title = "طابور العيادة";
        SemanticProperties.SetDescription(_active, "رقم التذكرة الحالية");
        var stack = new VerticalStackLayout { Spacing = 13, Padding = new Thickness(18, 24), MaximumWidthRequest = 710, HorizontalOptions = LayoutOptions.Center, WidthRequest = 710 };
        var scroll = new ScrollView { Content = stack };
        scroll.SizeChanged += (_, _) =>
        {
            if (scroll.Width > 0) stack.WidthRequest = Math.Min(710, scroll.Width);
        };
        Content = scroll;

        stack.Add(new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                Text("استقبال  /  عيادة", 13, Teal, true),
                Text("طابور العيادة", 31, Dark, true),
                Text("رتّب الدور بتذاكر مرقّمة، بدون أسماء أو اتصال بالإنترنت.", 15, Muted),
            },
        });

        stack.Add(Card(Dark, new VerticalStackLayout
        {
            Spacing = 3,
            Children = { Text("محطة النداء  •  ٠١", 14, Color.FromArgb("#C0E9DD"), true), _active, _activeNote },
        }));

        var stats = DoubleColumn();
        stats.Add(Card(White, new VerticalStackLayout { Children = { Text("بانتظار النداء", 13, Muted), _waiting } }), 0, 0);
        stats.Add(Card(White, new VerticalStackLayout { Children = { Text("المكتملة", 13, Muted), _completed } }), 1, 0);
        stack.Add(stats);

        stack.Add(_issue);
        var actions = DoubleColumn();
        actions.Add(_call, 0, 0);
        actions.Add(_finish, 1, 0);
        stack.Add(actions);
        stack.Add(_message);
        stack.Add(Card(White, new VerticalStackLayout
        {
            Spacing = 8,
            Children = { Text("التذاكر القادمة", 19, Dark, true), _queueInfo, _tickets },
        }));
        stack.Add(Card(White, new VerticalStackLayout
        {
            Spacing = 8,
            Children = { Text("آخر التذاكر المكتملة", 19, Dark, true), _history },
        }));
        stack.Add(_clear);
        stack.Add(Text("نسخة مستقلة • الأرقام محفوظة على هذا الجهاز فقط", 13, Muted));

        _issue.Clicked += (_, _) => Update(s => s.Issue(), s => $"صدرت التذكرة {Number(s.LastIssued)}.");
        _call.Clicked += (_, _) => Update(s => s.CallNext(), s => $"نُوديت التذكرة {Number(s.Active!.Value)}.");
        _finish.Clicked += (_, _) => Update(s => s.Finish(), s => $"اكتملت التذكرة {Number(s.Completed)}.");

        _clear.Clicked += async (_, _) =>
        {
            var snapshot = _state;
            if (!_loaded || snapshot.LastIssued == 0 || snapshot.Active is not null || snapshot.WaitingCount != 0) return;
            if (await DisplayAlertAsync("بدء طابور جديد", "راح ينمسح سجل التذاكر المكتملة لهذه الجولة، ويرجع الترقيم إلى ٠٠١.", "ابدأ من جديد", "إلغاء") && ReferenceEquals(_state, snapshot))
                Update(s => s.StartNewQueue(), _ => "بدأ طابور جديد.");
        };

        try { _state = _file.Load(); _loaded = true; }
        catch (Exception error) when (IsStorageError(error))
        {
            _message.TextColor = Color.FromArgb("#962C28");
            _message.Text = "تعذّر فتح السجل المحلي. لم يُعدّل الملف، وأوقفت عمليات الطابور.";
        }

        if (_loaded) _message.Text = "جاهز لإدارة الطابور.";
        Refresh();
    }

    private void Update(Func<QueueState, QueueState> change, Func<QueueState, string> status)
    {
        if (!_loaded) return;
        try
        {
            var next = change(_state);
            _file.Save(next);
            _state = next;
            _message.TextColor = Teal;
            _message.Text = status(next);
            Refresh();
        }
        catch (Exception error) when (IsStorageError(error))
        {
            _message.TextColor = Color.FromArgb("#962C28");
            _message.Text = "تعذّر حفظ التغيير. بقي الطابور بدون تعديل؛ حاول مرة ثانية.";
        }
    }

    private static bool IsStorageError(Exception error) =>
        error is IOException or InvalidDataException or UnauthorizedAccessException;

    private void Refresh()
    {
        _issue.IsEnabled = _loaded && _state.LastIssued < QueueState.MaxTicket;
        _call.IsEnabled = _loaded && _state.Active is null && _state.Next.HasValue;
        _finish.IsEnabled = _loaded && _state.Active is not null;
        _active.Text = _state.Active is int current ? Number(current) : "—";
        _activeNote.Text = !_loaded ? "السجل غير متاح" :
            _state.Active is null ? "ماكو تذكرة قيد الخدمة" : "تذكرة قيد الخدمة";
        _waiting.Text = _loaded ? Digits(_state.WaitingCount) : "—";
        _completed.Text = _loaded ? Digits(_state.Completed) : "—";
        _queueInfo.Text = !_loaded ? "التذاكر غير متاحة حالياً." :
            _state.WaitingCount == 0 ? "ماكو تذاكر تنتظر. تقدر تصدر أول تذكرة من الزر." :
            "أقدم تذكرة تنتظر تظهر أولاً.";
        _clear.IsEnabled = _loaded && _state.LastIssued > 0 && _state.Active is null && _state.WaitingCount == 0;
        _history.Clear();
        if (!_loaded || _state.Completed == 0)
            _history.Add(Text(_loaded ? "ماكو تذاكر مكتملة بعد." : "السجل غير متاح.", 14, Muted));
        else
            foreach (var number in _state.RecentlyCompleted)
                _history.Add(Text(Number(number) + "  ✓", 15, Dark, true));

        _tickets.Clear();
        var index = 0;
        foreach (var ticket in _state.Waiting.Take(8))
        {
            var entry = new HorizontalStackLayout
            {
                Spacing = 12,
                Children = { Text(Number(ticket), 18, Dark, true), Text(index++ == 0 ? "التالي" : "بانتظار", 15, Muted) },
            };
            _tickets.Add(Card(Mint, entry, 10));
        }

        if (_state.WaitingCount > 8)
            _tickets.Add(Text($"وتذاكر إضافية: {Digits(_state.WaitingCount - 8)}", 13, Muted));
    }

    private static Label Text(string text, double size, Color color, bool bold = false) => new()
    {
        Text = text, TextColor = color, FontSize = size, FontAutoScalingEnabled = true,
        VerticalTextAlignment = TextAlignment.Center,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
    };

    private static Button ActionButton(string title, Color background, Color foreground) => new()
    {
        Text = title, BackgroundColor = background, TextColor = foreground,
        FontSize = 15, FontAttributes = FontAttributes.Bold, CornerRadius = 13,
        MinimumHeightRequest = 52, Padding = new Thickness(8, 10),
    };

    private static Border Card(Color background, View content, int padding = 15) => new()
    {
        Content = content, BackgroundColor = background, Stroke = new SolidColorBrush(Outline),
        StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(15) },
        Padding = new Thickness(padding),
    };

    private static Grid DoubleColumn() => new()
    {
        ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)],
        ColumnSpacing = 8,
    };

    private static string Number(int value) => Arabic(value.ToString("D3", CultureInfo.InvariantCulture));
    private static string Digits(int value) => Arabic(value.ToString(CultureInfo.InvariantCulture));
    private static string Arabic(string digits) => new(digits.Select(d => (char)('٠' + d - '0')).ToArray());
}
