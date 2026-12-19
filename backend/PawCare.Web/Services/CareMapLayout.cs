using System.Globalization;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public enum MapNodeKind { Start, Bath, Trim, End }

// Một mốc trên bản đồ: tọa độ tâm (px, trong khung 1052 × cao), kích thước huy hiệu và ba dòng chữ
public record MapNode(MapNodeKind Kind, int Stage, double X, double Y, int Size, bool Next, bool Past, int Day,
    string L1, string L2, string L3, CareMilestone Milestone);

// Một chặng 30 ngày: vị trí, khoảng ngày và tiền dự kiến
public record MapStage(int Number, int Top, string Range, decimal Cost, bool PillRight);

// Nhãn "+N ngày" nằm giữa hai mốc liền kề
public record MapChip(double X, double Y, string Text);

// Bố cục bản đồ 3 chặng của trang Lộ trình (chỉ để vẽ; công thức lộ trình vẫn ở CareService).
// Mỗi chặng 1052 × 380, chặng lẻ đi từ trái sang phải, chặng chẵn đi ngược lại; đường nối các mốc là đường cong Catmull-Rom đổi sang Bézier.
public class CareMapLayout
{
    public const int Width = 1052;
    public const int StageHeight = 380;
    public const int StageGap = 18;
    public const int StageDays = 30;
    private const double X0 = 190, X1 = 850;
    private static readonly CultureInfo Vi = new("vi-VN");

    public int Height { get; private set; }
    public string PathD { get; private set; } = "";
    public List<MapNode> Nodes { get; } = new();
    public List<MapStage> Stages { get; } = new();
    public List<MapChip> Chips { get; } = new();

    public static string Vnd(decimal d) => string.Format(Vi, "{0:N0} ₫", d);
    private static string Ngay(DateOnly d) => d.ToString("dd/MM", CultureInfo.InvariantCulture);
    private static string Num(double v) => Math.Round(v, 1).ToString("0.#", CultureInfo.InvariantCulture);

    // Số thứ tự chặng (0–2) của một mốc theo số ngày kể từ ngày bắt đầu
    public static int ChangCuaNgay(int ngay) => ngay <= 0 ? 0 : Math.Min((ngay - 1) / StageDays, 2);

    private record Seed(MapNodeKind Kind, int Day, CareMilestone M);

    public static CareMapLayout Build(IReadOnlyList<CareMilestone> milestones, DateOnly start, DateOnly today)
    {
        var lay = new CareMapLayout { Height = 3 * StageHeight + 2 * StageGap };
        var rows = new List<Seed>[] { new(), new(), new() };
        foreach (var m in milestones.Where(m => !m.Outside).OrderBy(m => m.Date))
        {
            var day = m.Date.DayNumber - start.DayNumber;
            rows[ChangCuaNgay(day)].Add(new Seed(m.IsGrooming ? MapNodeKind.Trim : MapNodeKind.Bath, day, m));
        }
        rows[0].Insert(0, new Seed(MapNodeKind.Start, 0, null));
        rows[2].Add(new Seed(MapNodeKind.End, CareService.HorizonDays, null));

        var pts = new List<(double X, double Y)>();
        for (int r = 0; r < 3; r++)
        {
            var row = rows[r];
            int top = r * (StageHeight + StageGap), n = row.Count;
            bool rev = r % 2 == 1;
            var xs = row.Select((_, i) => n == 1 ? Width / 2.0 : X0 + (X1 - X0) * i / (n - 1)).ToList();
            if (rev) xs.Reverse();
            if (n == 0) pts.Add((Width / 2.0, top + 200));

            for (int i = 0; i < n; i++)
            {
                var s = row[i];
                bool next = s.M is { Next: true };
                double cy = top + (next ? 150 : (i % 2 == 1 ? 200 : 168));
                int size = next ? 112 : (s.Kind is MapNodeKind.Start or MapNodeKind.End ? 92 : 88);
                string l1, l2, l3;
                switch (s.Kind)
                {
                    case MapNodeKind.Start:
                        l1 = start == today ? "Hôm nay" : "Lần làm gần nhất"; l2 = Ngay(start); l3 = "Bắt đầu"; break;
                    case MapNodeKind.End:
                        l1 = Ngay(start.AddDays(CareService.HorizonDays)); l2 = "Ngày 90"; l3 = "Làm lộ trình mới"; break;
                    default:
                        l1 = Ngay(s.M.Date); l2 = s.M.Title; l3 = Vnd(s.M.Price);
                        if (next)
                        {
                            var con = s.M.Date.DayNumber - today.DayNumber;
                            l3 = (con <= 0 ? "hôm nay" : $"còn {con} ngày") + " · " + Vnd(s.M.Price);
                        }
                        break;
                }
                lay.Nodes.Add(new MapNode(s.Kind, r, Math.Round(xs[i], 1), cy, size, next, s.M is { Past: true }, s.Day, l1, l2, l3, s.M));
                pts.Add((xs[i], cy));
                if (i > 0 && s.Day - row[i - 1].Day > 0 && Math.Abs(xs[i] - xs[i - 1]) >= 170)
                {
                    var py = pts[^2].Y;
                    lay.Chips.Add(new MapChip(Math.Round((xs[i] + xs[i - 1]) / 2, 1), Math.Min(cy, py) - 46, "+" + (s.Day - row[i - 1].Day) + " ngày"));
                }
            }

            // Đoạn đường quay đầu sang chặng kế tiếp
            if (r < 2)
            {
                double ex = rev ? 64 : Width - 64;
                pts.Add((ex, top + StageHeight - 28));
                pts.Add((ex, top + StageHeight + StageGap + 40));
            }

            lay.Stages.Add(new MapStage(r + 1, top,
                Ngay(start.AddDays(r * StageDays + 1)) + " – " + Ngay(start.AddDays((r + 1) * StageDays)),
                row.Where(s => s.M != null).Sum(s => s.M.Price), r == 2));
        }

        lay.PathD = BuildPath(pts);
        return lay;
    }

    // Catmull-Rom → Bézier bậc ba, đi qua đúng tâm các mốc
    private static string BuildPath(List<(double X, double Y)> pts)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append('M').Append(Num(pts[0].X)).Append(' ').Append(Num(pts[0].Y));
        for (int i = 0; i < pts.Count - 1; i++)
        {
            var p0 = i > 0 ? pts[i - 1] : pts[i];
            var p1 = pts[i];
            var p2 = pts[i + 1];
            var p3 = i + 2 < pts.Count ? pts[i + 2] : p2;
            sb.Append(" C")
              .Append(Num(p1.X + (p2.X - p0.X) / 6)).Append(' ').Append(Num(p1.Y + (p2.Y - p0.Y) / 6)).Append(',')
              .Append(Num(p2.X - (p3.X - p1.X) / 6)).Append(' ').Append(Num(p2.Y - (p3.Y - p1.Y) / 6)).Append(',')
              .Append(Num(p2.X)).Append(' ').Append(Num(p2.Y));
        }
        return sb.ToString();
    }
}
