using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using CoverBenchmarking;

namespace KR_1.UI.Controls;

public partial class GraphCanvas : UserControl
{
    private const double NodeRadius = 16;
    private const double RepulseK = 2000;
    private const double AttractK = 0.05;
    private const double Damping = 0.85;
    private const int Iterations = 500;

    private static readonly SolidColorBrush EdgeBrush = new(Color.Parse("#433C36"));
    private static readonly SolidColorBrush NodeBrush = new(Color.Parse("#C47F3A"));
    private static readonly SolidColorBrush CoverBrush = new(Color.Parse("#E8A857"));
    private static readonly SolidColorBrush NoCoverBrush = new(Color.Parse("#5C5248"));
    private static readonly SolidColorBrush LabelBrush = new(Color.Parse("#EDE0D4"));

    // ── Styled properties ────────────────────────────────────────────────
    public static readonly StyledProperty<Graph?> GraphProperty =
        AvaloniaProperty.Register<GraphCanvas, Graph?>(nameof(Graph));

    public static readonly StyledProperty<HashSet<int>?> CoverProperty =
        AvaloniaProperty.Register<GraphCanvas, HashSet<int>?>(nameof(Cover));

    public Graph? Graph
    {
        get => this.GetValue(GraphProperty);
        set => this.SetValue(GraphProperty, value);
    }

    public HashSet<int>? Cover
    {
        get => this.GetValue(CoverProperty);
        set => this.SetValue(CoverProperty, value);
    }

    // ── Colours (from palette) ───────────────────────────────────────────

    private readonly Canvas canvas = null!;

    public GraphCanvas()
    {
        AvaloniaXamlLoader.Load(this);
        this.canvas = this.FindControl<Canvas>("Canvas")!;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == GraphProperty || change.Property == CoverProperty)
            this.Render();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        this.Render();
    }

    // ── Force-directed layout ────────────────────────────────────────────
    private void Render()
    {
        this.canvas.Children.Clear();
        if (this.Graph is null || this.Graph.VertexCount == 0) return;

        int n = this.Graph.VertexCount;
        double w = Math.Max(this.Bounds.Width, 200);
        double h = Math.Max(this.Bounds.Height, 200);
        double cx = w / 2, cy = h / 2;

        // Initial positions — evenly spaced on a circle
        var px = new double[n];
        var py = new double[n];
        double r = Math.Min(w, h) * 0.35;
        for (int i = 0; i < n; i++)
        {
            double angle = (2 * Math.PI * i / n) - (Math.PI / 2);
            px[i] = cx + (r * Math.Cos(angle));
            py[i] = cy + (r * Math.Sin(angle));
        }

        var vx = new double[n];
        var vy = new double[n];

        for (int iter = 0; iter < Iterations; iter++)
        {
            var fx = new double[n];
            var fy = new double[n];

            // Repulsion between all pairs
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    double dx = px[i] - px[j];
                    double dy = py[i] - py[j];
                    double dist2 = Math.Max((dx * dx) + (dy * dy), 1);
                    double f = RepulseK / dist2;
                    double dist = Math.Sqrt(dist2);
                    fx[i] += f * dx / dist;
                    fy[i] += f * dy / dist;
                    fx[j] -= f * dx / dist;
                    fy[j] -= f * dy / dist;
                }
            }

            // Attraction along edges
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    if (this.Graph.HasEdge(i, j))
                    {
                        double dx = px[j] - px[i];
                        double dy = py[j] - py[i];
                        fx[i] += AttractK * dx;
                        fy[i] += AttractK * dy;
                        fx[j] -= AttractK * dx;
                        fy[j] -= AttractK * dy;
                    }
                }
            }

            // Integrate
            for (int i = 0; i < n; i++)
            {
                vx[i] = (vx[i] + fx[i]) * Damping;
                vy[i] = (vy[i] + fy[i]) * Damping;
                px[i] = Math.Clamp(px[i] + vx[i], NodeRadius, w - NodeRadius);
                py[i] = Math.Clamp(py[i] + vy[i], NodeRadius, h - NodeRadius);
            }
        }

        // After the main simulation loop, add a separation pass
        bool moved = true;
        int separationPasses = 0;
        while (moved && separationPasses++ < 100)
        {
            moved = false;
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    double dx = px[j] - px[i];
                    double dy = py[j] - py[i];
                    double dist = Math.Sqrt((dx * dx) + (dy * dy));
                    double minDist = (NodeRadius * 2) + 8; // 8px padding between node edges

                    if (dist < minDist && dist > 0.001)
                    {
                        double overlap = (minDist - dist) / 2;
                        double nx = dx / dist * overlap;
                        double ny = dy / dist * overlap;
                        px[i] -= nx; py[i] -= ny;
                        px[j] += nx; py[j] += ny;

                        // Clamp to canvas bounds
                        px[i] = Math.Clamp(px[i], NodeRadius, w - NodeRadius);
                        py[i] = Math.Clamp(py[i], NodeRadius, h - NodeRadius);
                        px[j] = Math.Clamp(px[j], NodeRadius, w - NodeRadius);
                        py[j] = Math.Clamp(py[j], NodeRadius, h - NodeRadius);
                        moved = true;
                    }
                }
            }
        }

        // Draw edges
        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                if (this.Graph.HasEdge(i, j))
                {
                    var line = new Line
                    {
                        StartPoint = new Point(px[i], py[i]),
                        EndPoint = new Point(px[j], py[j]),
                        Stroke = EdgeBrush,
                        StrokeThickness = 1.5,
                    };
                    this.canvas.Children.Add(line);
                }
            }
        }

        // Draw nodes
        for (int i = 0; i < n; i++)
        {
            var brush = this.Cover is null ? NodeBrush
                      : this.Cover.Contains(i) ? CoverBrush
                      : NoCoverBrush;

            var ellipse = new Ellipse
            {
                Width = NodeRadius * 2,
                Height = NodeRadius * 2,
                Fill = brush,
                Stroke = EdgeBrush,
                StrokeThickness = 1,
            };
            Canvas.SetLeft(ellipse, px[i] - NodeRadius);
            Canvas.SetTop(ellipse, py[i] - NodeRadius);
            this.canvas.Children.Add(ellipse);

            var label = new TextBlock
            {
                Text = i.ToString(),
                Foreground = LabelBrush,
                FontSize = 11,
                FontWeight = FontWeight.SemiBold,
            };
            // Measure and centre — approximate until layout pass
            Canvas.SetLeft(label, px[i] - 5);
            Canvas.SetTop(label, py[i] - 7);
            this.canvas.Children.Add(label);
        }
    }
}
