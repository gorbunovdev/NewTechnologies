using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace NewTechnologiesWPF
{
    public partial class CalculatorWindow : Window
    {
        private New_technologies_GorbunovEntities _dbContext;

        // Коэффициенты для разных типов продукции
        private Dictionary<int, double> _productTypeCoefficients = new Dictionary<int, double>
        {
            { 1, 1.0 },  // Стандартный
            { 2, 1.2 },  // Премиум
            { 3, 0.8 },  // Эконом
            { 4, 1.5 }   // Профессиональный
        };

        // Процент брака для разных типов материалов
        private Dictionary<int, double> _materialDefectPercent = new Dictionary<int, double>
        {
            { 1, 5.0 },   // Пластик
            { 2, 3.0 },   // Металл
            { 3, 8.0 },   // Дерево
            { 4, 2.0 },   // Стекло
            { 5, 10.0 }   // Ткань
        };

        public class ProductTypeItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        public class MaterialTypeItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        public CalculatorWindow(New_technologies_GorbunovEntities dbContext)
        {
            InitializeComponent();
            _dbContext = dbContext;

            // Подписываемся на событие загрузки окна
            Loaded += CalculatorWindow_Loaded;
        }

        private void CalculatorWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Загружаем данные и рассчитываем после полной загрузки окна
            LoadData();
            Calculate();
        }

        private void LoadData()
        {
            try
            {
                // Загружаем статические данные для типов продукции
                var staticProductTypes = new List<ProductTypeItem>
                {
                    new ProductTypeItem { Id = 1, Name = "Стандартный" },
                    new ProductTypeItem { Id = 2, Name = "Премиум" },
                    new ProductTypeItem { Id = 3, Name = "Эконом" },
                    new ProductTypeItem { Id = 4, Name = "Профессиональный" }
                };
                ProductTypeComboBox.ItemsSource = staticProductTypes;
                ProductTypeComboBox.SelectedIndex = 0;

                // Загружаем статические данные для типов материалов
                var staticMaterialTypes = new List<MaterialTypeItem>
                {
                    new MaterialTypeItem { Id = 1, Name = "Пластик" },
                    new MaterialTypeItem { Id = 2, Name = "Металл" },
                    new MaterialTypeItem { Id = 3, Name = "Дерево" },
                    new MaterialTypeItem { Id = 4, Name = "Стекло" },
                    new MaterialTypeItem { Id = 5, Name = "Ткань" }
                };
                MaterialTypeComboBox.ItemsSource = staticMaterialTypes;
                MaterialTypeComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Расчет количества материала для производства продукции
        /// </summary>
        private int CalculateMaterialRequired()
        {
            try
            {
                var productType = ProductTypeComboBox.SelectedItem as ProductTypeItem;
                var materialType = MaterialTypeComboBox.SelectedItem as MaterialTypeItem;

                if (productType == null || materialType == null)
                    return 0;

                int productTypeId = productType.Id;
                int materialTypeId = materialType.Id;

                int requiredProductCount = int.TryParse(RequiredProductTextBox.Text, out int req) ? req : 0;
                int stockProductCount = int.TryParse(StockProductTextBox.Text, out int stock) ? stock : 0;
                double parameter1 = double.TryParse(Parameter1TextBox.Text, out double p1) ? p1 : 1.0;
                double parameter2 = double.TryParse(Parameter2TextBox.Text, out double p2) ? p2 : 1.0;

                // Получаем коэффициент типа продукции
                double productCoefficient = _productTypeCoefficients.ContainsKey(productTypeId)
                    ? _productTypeCoefficients[productTypeId]
                    : 1.0;

                // Получаем процент брака материала
                double defectPercent = _materialDefectPercent.ContainsKey(materialTypeId)
                    ? _materialDefectPercent[materialTypeId]
                    : 5.0;

                // Рассчитываем количество продукции для производства
                int productionCount = Math.Max(0, requiredProductCount - stockProductCount);

                if (productionCount <= 0)
                    return 0;

                // Рассчитываем количество материала на одну единицу продукции
                double materialPerUnit = parameter1 * parameter2 * productCoefficient;

                // Рассчитываем общее количество материала без учета брака
                double totalMaterial = productionCount * materialPerUnit;

                // Увеличиваем количество с учетом брака материала
                double totalWithDefect = totalMaterial * (1 + defectPercent / 100);

                // Округляем вверх до целого числа
                return (int)Math.Ceiling(totalWithDefect);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private void Calculate()
        {
            // Проверяем, что элемент ResultText существует
            if (ResultText != null)
            {
                int result = CalculateMaterialRequired();
                ResultText.Text = result.ToString();
            }
            else
            {
                // Если ResultText еще не инициализирован, пробуем найти его в визуальном дереве
                var resultTextControl = FindName("ResultText") as TextBlock;
                if (resultTextControl != null)
                {
                    int result = CalculateMaterialRequired();
                    resultTextControl.Text = result.ToString();
                }
            }
        }

        // Обработчики событий

        private void CalculateButton_Click(object sender, RoutedEventArgs e)
        {
            Calculate();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Calculate();
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Calculate();
        }

        private void NumberTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private void DoubleTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox == null) return;

            string newText = textBox.Text.Insert(textBox.SelectionStart, e.Text);

            bool isAllowed = true;
            foreach (char c in e.Text)
            {
                if (!char.IsDigit(c) && c != '.' && c != ',')
                {
                    isAllowed = false;
                    break;
                }
            }

            if (isAllowed)
            {
                newText = newText.Replace(',', '.');
                isAllowed = double.TryParse(newText, out double result) && result > 0;
            }

            e.Handled = !isAllowed;
        }
    }
}