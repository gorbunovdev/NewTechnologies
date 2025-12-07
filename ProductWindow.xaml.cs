using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace NewTechnologiesWPF
{
    public partial class ProductWindow : Window
    {
        private New_technologies_GorbunovEntities _dbContext;
        private int _productId;
        private bool _isEditMode;

        public class ProductViewModel
        {
            public int Id { get; set; }
            public string Article { get; set; }
            public int? ProductTypeId { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public string Image { get; set; }
            public decimal? MinPrice { get; set; }
            public decimal? Width { get; set; }
            public decimal? Height { get; set; }
            public decimal? Length { get; set; }
            public decimal? WeightWithoutPackaging { get; set; }
            public decimal? WeightWithPackaging { get; set; }
            public string QualityCertificate { get; set; }
            public string StandardNumber { get; set; }
            public decimal? CostPrice { get; set; }
            public TimeSpan? MakingTime { get; set; }
        }

        public ProductViewModel Product { get; set; }
        public string WindowTitle { get; set; }

        public ProductWindow(New_technologies_GorbunovEntities dbContext, int productId = 0)
        {
            InitializeComponent();
            _dbContext = dbContext;
            _productId = productId;
            _isEditMode = productId > 0;

            DataContext = this;
            Loaded += ProductWindow_Loaded;
        }

        private void ProductWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadProductTypes();

            if (_isEditMode)
            {
                LoadProduct();
                WindowTitle = "Редактирование продукции";
            }
            else
            {
                Product = new ProductViewModel();
                WindowTitle = "Добавление новой продукции";
            }
        }

        private void LoadProductTypes()
        {
            try
            {
                var productTypes = _dbContext.product_types.ToList();
                ProductTypeCombo.ItemsSource = productTypes;
                ProductTypeCombo.DisplayMemberPath = "name";
                ProductTypeCombo.SelectedValuePath = "id";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки типов продукции: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadProduct()
        {
            try
            {
                var product = _dbContext.products.Find(_productId);
                if (product != null)
                {
                    Product = new ProductViewModel
                    {
                        Id = product.id,
                        Article = product.article,
                        ProductTypeId = product.product_type_id,
                        Name = product.name,
                        Description = product.description,
                        Image = product.image,
                        MinPrice = (decimal?)product.min_price,
                        Width = (decimal?)product.width,
                        Height = (decimal?)product.height,
                        Length = (decimal?)product.length,
                        WeightWithoutPackaging = (decimal?)product.weight_without_packaging,
                        WeightWithPackaging = (decimal?)product.weight_with_packaging,
                        QualityCertificate = "", // В вашей базе нет этих полей
                        StandardNumber = "", // В вашей базе нет этих полей
                        CostPrice = (decimal?)product.cost_price,
                        MakingTime = product.making_time
                    };
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки продукции: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateProduct()) return;

            try
            {
                if (_isEditMode)
                {
                    // Обновление существующей продукции
                    var product = _dbContext.products.Find(_productId);
                    if (product != null)
                    {
                        UpdateProductEntity(product);
                        _dbContext.SaveChanges();
                        MessageBox.Show("Продукция успешно обновлена!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        DialogResult = true;
                    }
                }
                else
                {
                    // Добавление новой продукции
                    var product = new products();
                    UpdateProductEntity(product);
                    _dbContext.products.Add(product);
                    _dbContext.SaveChanges();
                    MessageBox.Show("Продукция успешно добавлена!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateProductEntity(products product)
        {
            product.article = Product.Article;
            product.product_type_id = Product.ProductTypeId;
            product.name = Product.Name;
            product.description = Product.Description;
            product.image = Product.Image;
            product.min_price = (double?)Product.MinPrice;
            product.width = (double?)Product.Width;
            product.height = (double?)Product.Height;
            product.length = (double?)Product.Length;
            product.weight_without_packaging = (double?)Product.WeightWithoutPackaging;
            product.weight_with_packaging = (double?)Product.WeightWithPackaging;
            product.cost_price = (double?)Product.CostPrice;

            // Обработка TimeSpan
            if (Product.MakingTime.HasValue)
            {
                product.making_time = Product.MakingTime.Value;
            }
            else
            {
                product.making_time = TimeSpan.Zero;
            }
        }

        private bool ValidateProduct()
        {
            if (string.IsNullOrWhiteSpace(Product.Article))
            {
                MessageBox.Show("Введите артикул продукции!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (Product.ProductTypeId == null || Product.ProductTypeId == 0)
            {
                MessageBox.Show("Выберите тип продукции!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(Product.Name))
            {
                MessageBox.Show("Введите название продукции!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (Product.MinPrice == null || Product.MinPrice <= 0)
            {
                MessageBox.Show("Введите корректную минимальную цену!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (Product.CostPrice == null || Product.CostPrice <= 0)
            {
                MessageBox.Show("Введите корректную себестоимость!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void BrowseImage_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Image Files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|All files (*.*)|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                Product.Image = dialog.FileName;
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}