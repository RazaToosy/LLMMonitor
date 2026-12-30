using LLMMonitor.App.ViewModels;
using ScottPlot.WPF;

namespace LLMMonitor.App.Controls;

public sealed class TrendChart : UserControl
{
    public static readonly DependencyProperty SeriesProperty = DependencyProperty.Register(
        nameof(Series), typeof(ChartSeries), typeof(TrendChart),
        new PropertyMetadata(null, (d, _) => ((TrendChart)d).Draw()));

    public ChartSeries? Series
    {
        get => (ChartSeries?)GetValue(SeriesProperty);
        set => SetValue(SeriesProperty, value);
    }

    private readonly WpfPlot _chart = new() { IsHitTestVisible = false, Focusable = false };

    public TrendChart()
    {
        Content = _chart;
        IsVisibleChanged += (_, _) => Draw();
        Loaded += (_, _) => Draw();
    }

    private ScottPlot.Color Colour(string key)
    {
        var colour = ((SolidColorBrush)FindResource(key)).Color;
        return new ScottPlot.Color(colour.R, colour.G, colour.B);
    }

    public void Draw()
    {
        if (!IsLoaded || !IsVisible || Series is not { } series)
            return;

        var plot = _chart.Plot;
        plot.Clear();
        plot.FigureBackground.Color = plot.DataBackground.Color = Colour("Card");
        plot.Axes.Color(Colour("Muted"));
        plot.Grid.MajorLineColor = Colour("BorderBrush");
        var x = Enumerable.Range(1 - series.First.Length, series.First.Length).Select(t => (double)t).ToArray();

        void Line(double[] samples, string colour, ScottPlot.LinePattern pattern)
        {
            var line = plot.Add.ScatterLine(x, samples);
            line.Color = Colour(colour);
            line.LineWidth = 2.5f;
            line.LinePattern = pattern;
        }

        Line(series.First, "Accent", ScottPlot.LinePattern.Solid);
        if (series.Second != null)
            Line(series.Second, "Second", ScottPlot.LinePattern.Dashed);

        plot.Axes.SetLimits(-60, 0, 0, series.Second == null ? 60 : 100);
        plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
            [-60, -45, -30, -15, 0], ["−60s", "−45s", "−30s", "−15s", "Now"]);
        _chart.Refresh();
    }
}
