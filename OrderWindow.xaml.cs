using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace NewTechnologiesWPF
{
    public partial class OrderWindow : Window, INotifyPropertyChanged
    {
        private New_technologies_GorbunovEntities _dbContext;
        private int _orderId;
        private bool _isEditMode;

        public class OrderItemViewModel : INotifyPropertyChanged
        {
            private int _quantity;
            private decimal _unitPrice;

            public int ProductId { get; set; }
            public string ProductName { get; set; }
            public string ProductArticle { get; set; }

            public decimal UnitPrice
            {
                get => _unitPrice;
                set
                {
                    _unitPrice = value;
                    OnPropertyChanged(nameof(UnitPrice));
                    OnPropertyChanged(nameof(TotalPrice));
                }
            }

            public int Quantity
            {
                get => _quantity;
                set
                {
                    _quantity = value;
                    OnPropertyChanged(nameof(Quantity));
                    OnPropertyChanged(nameof(TotalPrice));
                }
            }

            public decimal TotalPrice => UnitPrice * Quantity;

            public event PropertyChangedEventHandler PropertyChanged;
            protected virtual void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        public ObservableCollection<OrderItemViewModel> OrderItems { get; set; }

        public int? SelectedPartnerId { get; set; }
        public int? SelectedStatusId { get; set; }
        public int? SelectedManagerId { get; set; }
        public DateTime? OrderDate { get; set; }

        public decimal TotalAmount => OrderItems?.Sum(item => item.TotalPrice) ?? 0;
        public int TotalProductsCount => OrderItems?.Sum(item => item.Quantity) ?? 0;

        public string WindowTitle => _isEditMode ? $"Редактирование заявки №{_orderId}" : "Создание новой заявки";

        public OrderWindow(New_technologies_GorbunovEntities dbContext, int orderId = 0)
        {
            InitializeComponent();
            _dbContext = dbContext;
            _orderId = orderId;
            _isEditMode = orderId > 0;

            OrderItems = new ObservableCollection<OrderItemViewModel>();
            DataContext = this;
            Loaded += OrderWindow_Loaded;
        }

        private void OrderWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadComboBoxes();

            if (_isEditMode)
            {
                LoadOrder();
            }
            else
            {
                OrderDate = DateTime.Now;
                SelectedStatusId = 1; // Новая
            }
        }

        private void LoadComboBoxes()
        {
            try
            {
                // Загрузка партнеров
                var partners = _dbContext.partners
                    .Include(p => p.partner_types)
                    .OrderBy(p => p.company_name)
                    .ToList();
                PartnerCombo.ItemsSource = partners;

                // Загрузка статусов
                var statuses = _dbContext.order_status_types.ToList();
                StatusCombo.ItemsSource = statuses;

                // Загрузка менеджеров (сотрудники типа "Менеджер")
                var managers = _dbContext.employees
                    .Where(e => e.employee_type_id == 1)
                    .ToList()
                    .Select(e => new
                    {
                        id = e.id,
                        FullName = $"{e.surname} {e.name} {e.patronymic}".Trim()
                    })
                    .ToList();
                ManagerCombo.ItemsSource = managers;

                // Загрузка продукции
                var products = _dbContext.products
                    .Include(p => p.product_types)
                    .OrderBy(p => p.name)
                    .ToList();
                ProductCombo.ItemsSource = products;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOrder()
        {
            try
            {
                var order = _dbContext.orders
                    .Include(o => o.partners)
                    .Include(o => o.partners.partner_types)
                    .Include(o => o.employees)
                    .Include(o => o.order_status_types)
                    .Include(o => o.orders_content)
                    .Include(o => o.orders_content.Select(oc => oc.products))
                    .FirstOrDefault(o => o.id == _orderId);

                if (order != null)
                {
                    // Устанавливаем значения для комбобоксов
                    SelectedPartnerId = order.partner_id;
                    SelectedStatusId = order.order_status_type_id;
                    SelectedManagerId = order.employee_id;
                    OrderDate = order.date;

                    // ОБНОВЛЯЕМ ВЫБРАННЫЕ ЭЛЕМЕНТЫ В КОМБОБОКСАХ
                    if (SelectedPartnerId.HasValue)
                    {
                        // Ищем партнера в списке и устанавливаем его как выбранного
                        foreach (partners partner in PartnerCombo.Items)
                        {
                            if (partner.id == SelectedPartnerId.Value)
                            {
                                PartnerCombo.SelectedItem = partner;
                                break;
                            }
                        }

                        // Обновляем текст с информацией о партнере
                        PartnerTypeText.Text = order.partners?.partner_types?.name ?? "Не указан";
                        PartnerRatingText.Text = order.partners?.rating?.ToString() ?? "0";
                    }

                    if (SelectedStatusId.HasValue)
                    {
                        // Ищем статус в списке и устанавливаем его как выбранный
                        foreach (order_status_types status in StatusCombo.Items)
                        {
                            if (status.id == SelectedStatusId.Value)
                            {
                                StatusCombo.SelectedItem = status;
                                break;
                            }
                        }
                    }

                    if (SelectedManagerId.HasValue)
                    {
                        foreach (var manager in ManagerCombo.Items)
                        {
                            var idProperty = manager.GetType().GetProperty("id");
                            if (idProperty != null)
                            {
                                int managerId = (int)idProperty.GetValue(manager);
                                if (managerId == SelectedManagerId.Value)
                                {
                                    ManagerCombo.SelectedItem = manager;
                                    break;
                                }
                            }
                        }
                    }

                    // Загрузка товаров
                    OrderItems.Clear();
                    if (order.orders_content != null && order.orders_content.Any())
                    {
                        foreach (var item in order.orders_content)
                        {
                            var product = item.products;
                            OrderItems.Add(new OrderItemViewModel
                            {
                                ProductId = item.product_id ?? 0,
                                ProductName = product?.name ?? "Неизвестный товар",
                                ProductArticle = product?.article ?? "",
                                UnitPrice = (decimal)(product?.min_price ?? 0),
                                Quantity = item.count ?? 0
                            });
                        }
                    }

                    // Обновляем DataGrid
                    OrderItemsDataGrid.ItemsSource = null;
                    OrderItemsDataGrid.ItemsSource = OrderItems;

                    // Обновляем привязки
                    OnPropertyChanged(nameof(TotalAmount));
                    OnPropertyChanged(nameof(TotalProductsCount));

                    // Обновляем название окна
                    OnPropertyChanged(nameof(WindowTitle));
                }
                else
                {
                    MessageBox.Show("Заявка не найдена!", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявки: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void PartnerCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PartnerCombo.SelectedItem is partners partner)
            {
                PartnerTypeText.Text = partner.partner_types?.name ?? "Не указан";
                PartnerRatingText.Text = partner.rating?.ToString() ?? "0";
            }
        }

        private void ProductCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProductCombo.SelectedItem is products product)
            {
                ProductInfoText.Text = $"Артикул: {product.article}\n" +
                                      $"Тип: {product.product_types?.name}\n" +
                                      $"Цена: {product.min_price:N2} ₽\n" +
                                      $"Время изготовления: {product.making_time:hh\\:mm}\n" +
                                      $"Вес: {product.weight_without_packaging} кг";
            }
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите товар!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QuantityTextBox.Text, out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                QuantityTextBox.Focus();
                return;
            }

            var product = ProductCombo.SelectedItem as products;
            var existingItem = OrderItems.FirstOrDefault(item => item.ProductId == product.id);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                OrderItems.Add(new OrderItemViewModel
                {
                    ProductId = product.id,
                    ProductName = product.name,
                    ProductArticle = product.article,
                    UnitPrice = (decimal)(product.min_price ?? 0),
                    Quantity = quantity
                });
            }

            OrderItemsDataGrid.ItemsSource = null;
            OrderItemsDataGrid.ItemsSource = OrderItems;

            // Обновление привязок
            OnPropertyChanged(nameof(TotalAmount));
            OnPropertyChanged(nameof(TotalProductsCount));
        }

        private void RemoveItemButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var item = button?.DataContext as OrderItemViewModel;

            if (item != null)
            {
                OrderItems.Remove(item);

                // Обновление привязок
                OnPropertyChanged(nameof(TotalAmount));
                OnPropertyChanged(nameof(TotalProductsCount));
            }
        }

        private bool ValidateOrder()
        {
            if (SelectedPartnerId == null || SelectedPartnerId == 0)
            {
                MessageBox.Show("Выберите партнера!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                PartnerCombo.Focus();
                return false;
            }

            if (SelectedStatusId == null || SelectedStatusId == 0)
            {
                MessageBox.Show("Выберите статус заявки!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                StatusCombo.Focus();
                return false;
            }

            if (SelectedManagerId == null || SelectedManagerId == 0)
            {
                MessageBox.Show("Выберите менеджера!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                ManagerCombo.Focus();
                return false;
            }

            if (OrderDate == null)
            {
                MessageBox.Show("Введите дату заявки!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (OrderItems.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы один товар в заявку!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateOrder()) return;

            try
            {
                if (_isEditMode)
                {
                    UpdateOrder();
                }
                else
                {
                    CreateOrder();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CreateOrder()
        {
            var order = new orders
            {
                date = OrderDate,
                order_status_type_id = SelectedStatusId,
                employee_id = SelectedManagerId,
                partner_id = SelectedPartnerId,
                total_price = (int)TotalAmount
            };

            _dbContext.orders.Add(order);
            _dbContext.SaveChanges(); // Сохраняем, чтобы получить ID заявки

            // Добавляем товары
            foreach (var item in OrderItems)
            {
                var orderContent = new orders_content
                {
                    order_id = order.id,
                    product_id = item.ProductId,
                    count = item.Quantity
                };

                _dbContext.orders_content.Add(orderContent);
            }

            _dbContext.SaveChanges();
            MessageBox.Show("Заявка успешно создана!", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void UpdateOrder()
        {
            var order = _dbContext.orders
                .Include(o => o.orders_content)
                .FirstOrDefault(o => o.id == _orderId);

            if (order != null)
            {
                order.date = OrderDate;
                order.order_status_type_id = SelectedStatusId;
                order.employee_id = SelectedManagerId;
                order.partner_id = SelectedPartnerId;
                order.total_price = (int)TotalAmount;

                // Удаляем старые товары
                var oldItems = _dbContext.orders_content
                    .Where(oc => oc.order_id == _orderId)
                    .ToList();

                _dbContext.orders_content.RemoveRange(oldItems);

                // Добавляем новые товары
                foreach (var item in OrderItems)
                {
                    var orderContent = new orders_content
                    {
                        order_id = _orderId,
                        product_id = item.ProductId,
                        count = item.Quantity
                    };

                    _dbContext.orders_content.Add(orderContent);
                }

                _dbContext.SaveChanges();
                MessageBox.Show("Заявка успешно обновлена!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}