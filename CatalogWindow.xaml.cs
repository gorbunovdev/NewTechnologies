using System;
using System.ComponentModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace NewTechnologiesWPF
{
    public partial class CatalogWindow : Window, INotifyPropertyChanged
    {
        private New_technologies_GorbunovEntities _dbContext;

        private decimal _totalCostPrice;
        public decimal TotalCostPrice
        {
            get => _totalCostPrice;
            set
            {
                _totalCostPrice = value;
                OnPropertyChanged(nameof(TotalCostPrice));
                UpdateStatisticsText();
            }
        }

        private decimal _averagePrice;
        public decimal AveragePrice
        {
            get => _averagePrice;
            set
            {
                _averagePrice = value;
                OnPropertyChanged(nameof(AveragePrice));
                UpdateStatisticsText();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public CatalogWindow(New_technologies_GorbunovEntities dbContext)
        {
            InitializeComponent();
            _dbContext = dbContext;
            DataContext = this;
            Loaded += CatalogWindow_Loaded;
        }

        private void CatalogWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadProducts();
            LoadProductTypes();
        }

        private void LoadProducts()
        {
            try
            {
                _dbContext.products
                    .Include(p => p.product_types)
                    .Load();

                ProductsDataGrid.ItemsSource = _dbContext.products.Local;

                CalculateStatistics();

                UpdateStatisticsText();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки продукции: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadProductTypes()
        {
            try
            {
                var productTypes = _dbContext.product_types
                    .OrderBy(pt => pt.name)
                    .ToList();

                // Создаем специальный класс для "Все типы"
                var allTypesItem = new { id = 0, name = "Все типы" };
                var items = productTypes.Cast<object>().ToList();
                items.Insert(0, allTypesItem);

                ProductTypeFilter.ItemsSource = items;
                ProductTypeFilter.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки типов продукции: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateStatistics()
        {
            try
            {
                var products = _dbContext.products.Local
                    .Where(p => p.cost_price.HasValue && p.min_price.HasValue)
                    .ToList();

                if (products.Any())
                {
                    TotalCostPrice = (decimal)products.Sum(p => p.cost_price ?? 0);
                    AveragePrice = (decimal)products.Average(p => p.min_price ?? 0);
                }
                else
                {
                    TotalCostPrice = 0;
                    AveragePrice = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка расчета статистики: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateStatisticsText()
        {
            try
            {
                if (TotalItemsCount != null)
                    TotalItemsCount.Text = ProductsDataGrid.Items.Count.ToString();

                if (TotalCostPriceText != null)
                    TotalCostPriceText.Text = $"{TotalCostPrice:N2} ₽";

                if (AveragePriceText != null)
                    AveragePriceText.Text = $"{AveragePrice:N2} ₽";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления статистики: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var productWindow = new ProductWindow(_dbContext);
                productWindow.Owner = this;
                if (productWindow.ShowDialog() == true)
                {
                    LoadProducts();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии окна добавления: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                if (button?.DataContext is products product)
                {
                    var productWindow = new ProductWindow(_dbContext, product.id);
                    productWindow.Owner = this;
                    if (productWindow.ShowDialog() == true)
                    {
                        LoadProducts();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии окна редактирования: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                if (button?.DataContext is products product)
                {
                    var result = MessageBox.Show(
                        $"Вы уверены, что хотите удалить продукцию '{product.name}'?",
                        "Подтверждение удаления",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        // Проверяем, используется ли продукт в заявках
                        var usedInOrders = _dbContext.orders_content
                            .Any(oc => oc.product_id == product.id);

                        if (usedInOrders)
                        {
                            MessageBox.Show(
                                "Невозможно удалить продукцию, так как она используется в заявках!",
                                "Ошибка удаления",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }

                        _dbContext.products.Remove(product);
                        _dbContext.SaveChanges();

                        MessageBox.Show("Продукция удалена успешно!",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                        LoadProducts();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ProductsDataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                var product = ProductsDataGrid.SelectedItem as products;
                if (product != null)
                {
                    var productWindow = new ProductWindow(_dbContext, product.id);
                    productWindow.Owner = this;
                    productWindow.ShowDialog();

                    if (productWindow.DialogResult == true)
                    {
                        LoadProducts();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии продукции: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterProducts();
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            FilterProducts();
        }

        private void FilterProducts()
        {
            try
            {
                var searchText = SearchTextBox?.Text?.ToLower() ?? string.Empty;
                var selectedItem = ProductTypeFilter.SelectedItem;

                // Получаем ID выбранного типа (0 для "Все типы")
                int? selectedTypeId = null;
                if (selectedItem is product_types selectedType)
                {
                    selectedTypeId = selectedType.id;
                }
                else if (selectedItem is var anonymousType && anonymousType.GetType().GetProperty("id")?.GetValue(anonymousType) is int id && id > 0)
                {
                    selectedTypeId = id;
                }

                var filtered = _dbContext.products.Local
                    .Where(p =>
                        (string.IsNullOrEmpty(searchText) ||
                         (p.article != null && p.article.ToLower().Contains(searchText)) ||
                         (p.name != null && p.name.ToLower().Contains(searchText)) ||
                         (p.description != null && p.description.ToLower().Contains(searchText))) &&
                        (!selectedTypeId.HasValue || selectedTypeId == 0 || p.product_type_id == selectedTypeId))
                    .ToList();

                ProductsDataGrid.ItemsSource = filtered;

                // Пересчитываем статистику для отфильтрованных данных
                CalculateStatisticsForFiltered(filtered);
                UpdateStatisticsText();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка фильтрации: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateStatisticsForFiltered(System.Collections.IList filteredProducts)
        {
            try
            {
                var products = filteredProducts.Cast<products>()
                    .Where(p => p.cost_price.HasValue && p.min_price.HasValue)
                    .ToList();

                if (products.Any())
                {
                    TotalCostPrice = (decimal)products.Sum(p => p.cost_price ?? 0);
                    AveragePrice = (decimal)products.Average(p => p.min_price ?? 0);
                }
                else
                {
                    TotalCostPrice = 0;
                    AveragePrice = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка расчета статистики: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}