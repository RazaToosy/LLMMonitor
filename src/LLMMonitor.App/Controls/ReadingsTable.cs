using LLMMonitor.App.ViewModels;

namespace LLMMonitor.App.Controls;

// Reuse the visual cells across ticks so column widths, focus and tooltips remain stable.
public sealed class ReadingsTable : Grid
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data), typeof(Table), typeof(ReadingsTable),
        new PropertyMetadata(null, (d, e) => ((ReadingsTable)d).Update((Table?)e.NewValue)));

    public Table? Data
    {
        get => (Table?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    private Column[] _columns = [];
    private readonly List<TextBlock> _cells = [];

    private void Update(Table? data)
    {
        if (data == null)
            return;

        if (!_columns.SequenceEqual(data.Headers) || RowDefinitions.Count != data.Rows.Length + 1)
        {
            _columns = data.Headers;
            _cells.Clear();
            Children.Clear();
            ColumnDefinitions.Clear();
            RowDefinitions.Clear();
            foreach (var col in _columns)
                ColumnDefinitions.Add(new() { Width = new GridLength(col.Weight, GridUnitType.Star) });

            for (int row = 0; row <= data.Rows.Length; row++)
            {
                RowDefinitions.Add(new() { Height = GridLength.Auto });
                var stripe = new Border { BorderThickness = new(0, row > 1 ? 1 : 0, 0, 0) };
                stripe.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                if (row == 0)
                    stripe.SetResourceReference(Border.BackgroundProperty, "Nav");
                SetRow(stripe, row);
                SetColumnSpan(stripe, _columns.Length);
                Children.Add(stripe);
                for (int col = 0; col < _columns.Length; col++)
                {
                    var cell = new TextBlock
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new(10, 9, 5, 9),
                        FontSize = row == 0 ? 12 : 13,
                        FontWeight = row == 0 || col == 0 ? FontWeights.SemiBold : FontWeights.Normal
                    };
                    if (row == 0)
                    {
                        cell.Text = _columns[col].Label;
                        cell.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
                    }
                    else
                        _cells.Add(cell);
                    SetColumn(cell, col);
                    SetRow(cell, row);
                    Children.Add(cell);
                }
            }
        }

        int i = 0;
        foreach (var item in data.Rows.SelectMany(row => row))
        {
            var block = _cells[i++];
            block.Text = item.Text;
            block.ToolTip = item.Hint;
            block.SetResourceReference(TextBlock.ForegroundProperty, item.Highlight ? "Accent" : "Ink");
        }
    }
}
