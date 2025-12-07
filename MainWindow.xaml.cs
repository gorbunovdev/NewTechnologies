using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace NewTechnologiesWPF
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        // Модель заявки для отображения в виде карточки
        public class OrderCardViewModel
        {
            public int Id { get; set; }
            public string OrderNumber { get; set; }
            public DateTime CreationDate { get; set; }
            public DateTime? CompletionDate { get; set; }

            // Информация о партнере
            public string PartnerType { get; set; }
            public string PartnerName { get; set; }
            public string PartnerAddress { get; set; }
            public string PartnerPhone { get; set; }
            public int PartnerRating { get; set; }
            public int PartnerId { get; set; }

            // Информация о заявке
            public string Status { get; set; }
            public Brush StatusBackground { get; set; }
            public Brush StatusForeground { get; set; }
            public decimal TotalAmount { get; set; }
            public string PaymentIcon { get; set; }
            public int ProductCount { get; set; }
            public string ManagerName { get; set; }
            public bool IsPrepaid { get; set; }
            public bool IsCompleted { get; set; }
        }

        public class PartnerViewModel
        {
            public int Id { get; set; }
            public string CompanyName { get; set; }
            public string PartnerType { get; set; }
            public int Rating { get; set; }
            public string ContactInfo { get; set; }
        }

        private PartnerViewModel _selectedPartner;
        public PartnerViewModel SelectedPartner
        {
            get => _selectedPartner;
            set
            {
                _selectedPartner = value;
                OnPropertyChanged(nameof(SelectedPartner));
                OnPropertyChanged(nameof(SelectedPartner.ContactInfo));
            }
        }

        private string _currentDateTime;
        public string CurrentDateTime
        {
            get => _currentDateTime;
            set
            {
                _currentDateTime = value;
                OnPropertyChanged(nameof(CurrentDateTime));
            }
        }

        private ObservableCollection<OrderCardViewModel> _orders;
        private List<OrderCardViewModel> _allOrders;
        private List<PartnerViewModel> _partners;
        private New_technologies_GorbunovEntities _dbContext;

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;

            _orders = new ObservableCollection<OrderCardViewModel>();

            // Устанавливаем ItemsSource для ItemsControl
            if (OrdersItemsControl != null)
            {
                OrdersItemsControl.ItemsSource = _orders;
            }

            InitializeData();

            // Запуск обновления времени
            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += (s, e) => CurrentDateTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
            timer.Start();
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            InitializeDbContext();
            LoadOrders();
            LoadPartners();
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            _dbContext?.Dispose();
        }

        private void InitializeDbContext()
        {
            try
            {
                _dbContext = new New_technologies_GorbunovEntities();
                _dbContext.Configuration.LazyLoadingEnabled = false;
                _dbContext.Configuration.ProxyCreationEnabled = false;

                if (StatusText != null)
                    StatusText.Text = "База данных подключена";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к базе данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                if (StatusText != null)
                    StatusText.Text = "Ошибка подключения к БД";
            }
        }

        private void InitializeData()
        {
            _allOrders = new List<OrderCardViewModel>();
            _partners = new List<PartnerViewModel>();

            SelectedPartner = new PartnerViewModel
            {
                CompanyName = "Новые Технологии",
                Rating = 5,
                ContactInfo = "sales@newtech.ru | +7 (999) 123-45-67"
            };

            CurrentDateTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
        }

        private void LoadOrders()
        {
            if (_dbContext == null) return;

            try
            {
                // Очищаем текущие заявки
                _orders.Clear();

                // Загрузка данных из базы через Entity Framework
                var ordersFromDb = _dbContext.orders
                    .Include(o => o.order_status_types)
                    .Include(o => o.employees)
                    .Include(o => o.orders_content)
                    .Include(o => o.orders_content.Select(oc => oc.products))
                    .Include(o => o.partners)
                    .Include(o => o.partners.partner_types)
                    .ToList();

                // Преобразование данных из Entity в ViewModel
                foreach (var order in ordersFromDb)
                {
                    // Получаем менеджера
                    string managerName = "Не назначен";
                    if (order.employees != null)
                    {
                        managerName = $"{order.employees.surname} {order.employees.name}";
                        if (!string.IsNullOrWhiteSpace(order.employees.patronymic))
                            managerName += $" {order.employees.patronymic}";
                    }

                    // Получаем партнера
                    var partner = order.partners;

                    // Получаем статус
                    var statusName = order.order_status_types?.name ?? "Новая";
                    var statusColors = GetStatusColor(statusName);

                    var orderViewModel = new OrderCardViewModel
                    {
                        Id = order.id,
                        OrderNumber = $"ORD-{order.id:D6}",
                        CreationDate = order.date ?? DateTime.Now,
                        CompletionDate = null,

                        // Информация о партнере
                        PartnerType = partner?.partner_types?.name ?? "Не указан",
                        PartnerName = partner?.company_name ?? "Не указано",
                        PartnerAddress = partner?.adress ?? "Адрес не указан",
                        PartnerPhone = partner?.phone ?? "Телефон не указан",
                        PartnerRating = partner?.rating ?? 0,
                        PartnerId = partner?.id ?? 0,

                        // Информация о заявке
                        Status = statusName,
                        StatusBackground = statusColors.bgColor,
                        StatusForeground = statusColors.fgColor,
                        TotalAmount = order.total_price ?? 0,
                        PaymentIcon = "/Resources/payment_pending.png",
                        ProductCount = order.orders_content?.Sum(oc => oc.count) ?? 0,
                        ManagerName = managerName,
                        IsPrepaid = false,
                        IsCompleted = statusName.ToLower() == "выполнено"
                    };

                    _orders.Add(orderViewModel);
                }

                // Сохраняем все заявки для фильтрации
                _allOrders = _orders.ToList();

                // Обновление статистики
                UpdateStatistics();

                if (StatusText != null)
                    StatusText.Text = $"Загружено {_orders.Count} заявок из базы данных";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке заявок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                if (StatusText != null)
                    StatusText.Text = "Ошибка при загрузке заявок";
            }
        }

        private void LoadPartners()
        {
            if (_dbContext == null) return;

            try
            {
                // Загрузка партнеров из базы данных
                var partnersFromDb = _dbContext.partners
                    .Include(p => p.partner_types)
                    .ToList();

                _partners = partnersFromDb.Select(p => new PartnerViewModel
                {
                    Id = p.id,
                    CompanyName = p.company_name,
                    PartnerType = p.partner_types?.name,
                    Rating = p.rating ?? 0,
                    ContactInfo = $"{p.phone} | {p.email}"
                }).ToList();

                if (PartnersCount != null)
                    PartnersCount.Text = _partners.Count.ToString();

                if (StatusText != null)
                    StatusText.Text = $"Загружено {_partners.Count} партнеров";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке партнеров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private (Brush bgColor, Brush fgColor) GetStatusColor(string status)
        {
            try
            {
                // Используем статические кисти для надежности
                switch (status.ToLower())
                {
                    case "новая":
                        return (new SolidColorBrush(Color.FromArgb(255, 227, 242, 253)),
                                new SolidColorBrush(Color.FromArgb(255, 21, 101, 192)));
                    case "в обработке":
                        return (new SolidColorBrush(Color.FromArgb(255, 255, 243, 224)),
                                new SolidColorBrush(Color.FromArgb(255, 239, 108, 0)));
                    case "в производстве":
                        return (new SolidColorBrush(Color.FromArgb(255, 232, 245, 232)),
                                new SolidColorBrush(Color.FromArgb(255, 46, 125, 50)));
                    case "готово к отгрузке":
                        return (new SolidColorBrush(Color.FromArgb(255, 243, 229, 245)),
                                new SolidColorBrush(Color.FromArgb(255, 123, 31, 162)));
                    case "выполнено":
                        return (new SolidColorBrush(Color.FromArgb(255, 232, 234, 246)),
                                new SolidColorBrush(Color.FromArgb(255, 40, 53, 147)));
                    default:
                        return (Brushes.White, Brushes.Black);
                }
            }
            catch
            {
                return (Brushes.White, Brushes.Black);
            }
        }

        private void UpdateStatistics()
        {
            try
            {
                if (TotalOrdersCount != null)
                    TotalOrdersCount.Text = _orders.Count.ToString();

                var totalAmount = _orders.Sum(o => o.TotalAmount);
                if (TotalOrdersAmount != null)
                    TotalOrdersAmount.Text = $"{totalAmount:N0} ₽";

                // Подсчет активных заявок (не выполненных)
                var activeOrders = _orders.Count(o => !o.IsCompleted);
                if (ActiveOrdersCount != null)
                    ActiveOrdersCount.Text = activeOrders.ToString();

                if (PartnersCount != null)
                    PartnersCount.Text = _partners.Count.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении статистики: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Обработчики событий для кнопок
        private void NewOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_dbContext == null)
            {
                MessageBox.Show("База данных не подключена!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                var orderWindow = new OrderWindow(_dbContext);
                orderWindow.Owner = this;
                if (orderWindow.ShowDialog() == true)
                {
                    LoadOrders();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии окна заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CatalogBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_dbContext == null)
            {
                MessageBox.Show("База данных не подключена!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                var catalogWindow = new CatalogWindow(_dbContext);
                catalogWindow.Owner = this;
                catalogWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии каталога: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateBtn_Click(object sender, RoutedEventArgs e)
        {
            var calculatorWindow = new CalculatorWindow(_dbContext);
            calculatorWindow.Owner = this;
            calculatorWindow.ShowDialog();
        }

        private void RefreshBtn_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
            LoadPartners();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterOrders();
        }

        private void FilterOrders()
        {
            if (_allOrders == null || _orders == null) return;

            var searchText = SearchTextBox?.Text?.ToLower() ?? string.Empty;

            try
            {
                var filtered = _allOrders.Where(o =>
                    (o.PartnerName?.ToLower() ?? "").Contains(searchText) ||
                    (o.PartnerType?.ToLower() ?? "").Contains(searchText) ||
                    (o.OrderNumber?.ToLower() ?? "").Contains(searchText) ||
                    (o.Status?.ToLower() ?? "").Contains(searchText) ||
                    (o.PartnerAddress?.ToLower() ?? "").Contains(searchText) ||
                    (o.ManagerName?.ToLower() ?? "").Contains(searchText)).ToList();

                _orders.Clear();
                foreach (var order in filtered)
                {
                    _orders.Add(order);
                }

                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при фильтрации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Обработчик клика по карточке заявки
        private void OrderCard_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2) // Двойной клик
            {
                OpenOrderEditWindow(sender);
            }
        }

        private void OpenOrderEditWindow(object sender)
        {
            if (_dbContext == null)
            {
                MessageBox.Show("База данных не подключена!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                // Получаем Border, на который кликнули
                var border = sender as Border;
                if (border?.DataContext is OrderCardViewModel orderCard)
                {
                    // Создаем и открываем окно редактирования заявки
                    var orderWindow = new OrderWindow(_dbContext, orderCard.Id);
                    orderWindow.Owner = this;

                    if (orderWindow.ShowDialog() == true)
                    {
                        // Обновляем список заявок после закрытия окна
                        LoadOrders();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}