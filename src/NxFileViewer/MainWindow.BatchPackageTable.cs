using System.Collections.Generic;
using System.Linq;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace NxFileViewer.Avalonia;

public partial class MainWindow
{
    private static readonly HashSet<string> PackageDetailColumns =
    [
        nameof(BatchRow.Signature), nameof(BatchRow.Integrity), nameof(BatchRow.ContentType), nameof(BatchRow.TitleId), nameof(BatchRow.Version),
        nameof(BatchRow.MinimumSystemVersion), nameof(BatchRow.BaseTitleId), nameof(BatchRow.MasterKey),
        nameof(BatchRow.MinimumApplicationVersion), nameof(BatchRow.Distribution), nameof(BatchRow.BuildId),
        nameof(BatchRow.Demo), nameof(BatchRow.Security), nameof(BatchRow.Permissions), nameof(BatchRow.AcidSignature),
        nameof(BatchRow.Title), nameof(BatchRow.Publisher), nameof(BatchRow.DisplayVersion), nameof(BatchRow.Languages)
    ];
    private readonly Dictionary<DataGrid, BatchRow> _batchPackageTables = [];
    private bool _resettingBatchColumns;
    private bool _syncingBatchPackageSelection;

    private void BatchExpandPackagesChanged(object? sender, RoutedEventArgs e)
    {
        if (BatchResults is { } grid && sender is CheckBox checkBox)
            grid.RowDetailsVisibilityMode = checkBox.IsChecked == true
                ? DataGridRowDetailsVisibilityMode.Visible
                : DataGridRowDetailsVisibilityMode.VisibleWhenSelected;
    }

    private bool IsBatchPackageTableEvent(object? source) =>
        (source as global::Avalonia.Visual)?.FindAncestorOfType<DataGrid>(includeSelf: true) is { } grid &&
        _batchPackageTables.ContainsKey(grid);

    private void LoadBatchPackageTable(object? sender, DataGridRowDetailsEventArgs e)
    {
        if (e.DetailsElement is not DataGrid grid || e.Row.DataContext is not BatchRow { ShowPackageDetails: true } row) return;
        _batchPackageTables[grid] = row;
        grid.SelectionChanged -= BatchPackageSelectionChanged;
        grid.SelectionChanged += BatchPackageSelectionChanged;
        grid.CanUserReorderColumns = false;
        grid.CanUserResizeColumns = false;
        grid.ItemsSource = new DataGridCollectionView(row.PackageDetails.ToArray());
        SetBatchPackageColumns(grid);
        if (ReferenceEquals(BatchResults.SelectedItem, row) && _batchContentChoice?.SelectedItem is BatchContentOption option)
            SelectBatchPackageTablePart(row, option.Row.PartNumber);
    }

    private void BatchPackageSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncingBatchPackageSelection || sender is not DataGrid grid || !ReferenceEquals(e.Source, grid) ||
            grid.SelectedItem is not BatchRow part || !_batchPackageTables.TryGetValue(grid, out var parent)) return;

        // Selecting another parent initializes its overview and can also update the detail grid.
        var partNumber = part.PartNumber;
        BatchResults.SelectedItem = parent;
        if (_batchContentChoice?.ItemsSource is BatchContentOption[] options)
            _batchContentChoice.SelectedItem = options.FirstOrDefault(option => option.Row.PartNumber == partNumber);
    }

    private void SelectBatchPackageTablePart(BatchRow parent, int partNumber)
    {
        var grid = _batchPackageTables.FirstOrDefault(pair => ReferenceEquals(pair.Value, parent)).Key;
        if (grid?.ItemsSource is not DataGridCollectionView view) return;
        var part = view.OfType<BatchRow>().FirstOrDefault(row => row.PartNumber == partNumber);
        if (ReferenceEquals(grid.SelectedItem, part)) return;
        _syncingBatchPackageSelection = true;
        try { grid.SelectedItem = part; }
        finally { _syncingBatchPackageSelection = false; }
    }

    private void UnloadBatchPackageTable(object? sender, DataGridRowDetailsEventArgs e)
    {
        if (e.DetailsElement is DataGrid grid)
        {
            _batchPackageTables.Remove(grid);
            grid.SelectionChanged -= BatchPackageSelectionChanged;
            grid.ItemsSource = null;
        }
    }

    private DataGridTextColumn CreateBatchTextColumn(string field, Binding binding)
    {
        DataGridTextColumn column = field switch
        {
            nameof(BatchRow.Signature) or nameof(BatchRow.Integrity) =>
                new VerificationTextColumn(text => ApplyIntegrityColor(text, text.Text)),
            nameof(BatchRow.Security) => new VerificationTextColumn(text => ApplySecurityColor(text, text.Text)),
            _ => new DataGridTextColumn()
        };
        column.Binding = binding;
        return column;
    }

    private sealed class VerificationTextColumn(System.Action<TextBlock> applyColor) : DataGridTextColumn
    {
        protected override Control GenerateElement(DataGridCell cell, object dataItem)
        {
            var element = base.GenerateElement(cell, dataItem);
            if (element is TextBlock text)
            {
                applyColor(text);
                text.PropertyChanged += (_, change) =>
                {
                    if (change.Property == TextBlock.TextProperty) applyColor(text);
                };
            }
            return element;
        }
    }

    private void RefreshBatchPackageTables()
    {
        if (_resettingBatchColumns) return;
        foreach (var grid in _batchPackageTables.Keys.ToArray()) SetBatchPackageColumns(grid);
    }

    private void SetBatchPackageColumns(DataGrid grid)
    {
        var view = grid.ItemsSource as DataGridCollectionView;
        var sorts = view?.SortDescriptions.ToArray();
        grid.Columns.Clear();
        grid.Columns.Add(new DataGridTextColumn { Header = "Nr.", Binding = new Binding(nameof(BatchRow.PartNumber)), Width = new DataGridLength(42) });
        foreach (var source in BatchResults.Columns.OrderBy(column => column.DisplayIndex))
        {
            var path = ColumnPath(source);
            if (path == null || !PackageDetailColumns.Contains(path)) continue;
            var minimumWidth = path switch
            {
                nameof(BatchRow.TitleId) or nameof(BatchRow.BaseTitleId) => 145,
                nameof(BatchRow.Title) => 240,
                _ => 90
            };
            var binding = path switch
            {
                nameof(BatchRow.Signature) => new Binding(nameof(BatchRow.ContentSignature)) { TargetNullValue = _text.Signature_Unchecked },
                nameof(BatchRow.Integrity) => new Binding(nameof(BatchRow.ContentIntegrity)) { TargetNullValue = _text.NcasIntegrity_Unchecked },
                _ => new Binding(path)
            };
            var column = CreateBatchTextColumn(path, binding);
            column.Header = source.Header;
            column.IsVisible = source.IsVisible;
            column.MinWidth = minimumWidth;
            column.Width = DataGridLength.Auto;
            column.SortMemberPath = path == binding.Path ? source.SortMemberPath : binding.Path;
            grid.Columns.Add(column);
        }
        if (view == null || sorts == null) return;
        using (view.DeferRefresh())
        {
            view.SortDescriptions.Clear();
            foreach (var sort in sorts.Where(sort => grid.Columns.Any(column => column.IsVisible &&
                (string.IsNullOrEmpty(column.SortMemberPath) ? ColumnPath(column) : column.SortMemberPath) == sort.PropertyPath)))
                view.SortDescriptions.Add(sort);
        }
    }
}
