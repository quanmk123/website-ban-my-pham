using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Cosmetics.ApplicationCore.Entities;
using Cosmetics.ApplicationCore.Entities.OrderAggregate;
using Cosmetics.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cosmetics.WpfApp;

public partial class MainWindow : Window
{
    private List<CatalogItem> _allProducts = new();
    private List<Order> _allOrders = new();
    private readonly ObservableCollection<PosCartItem> _posCart = new();
    private List<CustomerDisplayItem> _allCustomers = new();
    private List<AccountDisplayItem> _allAccounts = new();
    private List<ActivityLogDisplayItem> _allActivityLogs = new();

    private string _currentRole = "Admin";
    private string _currentUserDisplayName = "Chủ cửa hàng (Admin)";
    private string _currentUserEmail = "admin@beauty.com";

    public MainWindow() : this("Admin", "Chủ cửa hàng (Admin)", "admin@beauty.com")
    {
    }

    public MainWindow(string role, string roleDisplayName, string email)
    {
        InitializeComponent();
        _currentRole = role;
        _currentUserDisplayName = roleDisplayName;
        _currentUserEmail = email;
        DgPosCart.ItemsSource = _posCart;
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyRolePermissions();
        await LoadDataAsync();
        await LogActivityAsync("Đăng nhập", $"Đăng nhập thành công với vai trò {_currentUserDisplayName}");
    }

    private void ApplyRolePermissions()
    {
        TxtCurrentUserRole.Text = _currentUserDisplayName;
        TxtCurrentUserEmail.Text = _currentUserEmail;

        if (_currentRole == "Manager" || _currentRole == "QuanLyKho")
        {
            // Quản lý kho: Thấy Dashboard, Kho hàng, Khách hàng. Ẩn POS, Đơn hàng, Quản lý tài khoản
            BtnNavPos.Visibility = Visibility.Collapsed;
            BtnNavOrders.Visibility = Visibility.Collapsed;
            BtnNavAccounts.Visibility = Visibility.Collapsed;
            SwitchTab("Products");
        }
        else if (_currentRole == "Cashier" || _currentRole == "ThuNgan")
        {
            // Thu ngân: Thấy POS, Đơn hàng, Khách hàng. Ẩn Dashboard, Kho hàng, xuất Excel, Quản lý tài khoản
            BtnNavDashboard.Visibility = Visibility.Collapsed;
            BtnNavProducts.Visibility = Visibility.Collapsed;
            BtnExportExcel.Visibility = Visibility.Collapsed;
            BtnNavAccounts.Visibility = Visibility.Collapsed;
            SwitchTab("Pos");
        }
        else
        {
            // Admin: Toàn quyền hiển thị đầy đủ
            BtnNavDashboard.Visibility = Visibility.Visible;
            BtnNavPos.Visibility = Visibility.Visible;
            BtnNavProducts.Visibility = Visibility.Visible;
            BtnNavOrders.Visibility = Visibility.Visible;
            BtnNavCustomers.Visibility = Visibility.Visible;
            BtnNavAccounts.Visibility = Visibility.Visible;
            BtnExportExcel.Visibility = Visibility.Visible;
            SwitchTab("Dashboard");
        }
    }

    private async Task LoadDataAsync()
    {
        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();

            // 1. Nạp danh sách sản phẩm kèm Brand & Type
            _allProducts = await context.CatalogItems
                .Include(i => i.CatalogBrand)
                .Include(i => i.CatalogType)
                .OrderByDescending(i => i.Id)
                .ToListAsync();

            // 2. Nạp danh sách đơn hàng kèm OrderItems
            _allOrders = await context.Orders
                .Include(o => o.OrderItems)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            // 3. Cập nhật Dashboard
            UpdateDashboard();

            // 4. Cập nhật POS
            FilterPosProducts();

            // 5. Cập nhật Kho sản phẩm
            FilterCatalogProducts();

            // 6. Cập nhật danh sách đơn hàng
            FilterOrders();

            // 7. Cập nhật danh sách khách hàng
            UpdateCustomers();

            // 8. Cập nhật tài khoản & nhật ký
            UpdateAccounts();
            UpdateActivityLogs();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ================= 1. XỬ LÝ DASHBOARD =================
    private void UpdateDashboard()
    {
        // Doanh thu từ các đơn hoàn thành
        decimal totalRevenue = _allOrders
            .Where(o => o.Status == OrderStatus.Completed)
            .Sum(o => o.TotalPrice);
        TxtStatRevenue.Text = totalRevenue.ToString("N0") + " ₫";

        // Tổng số đơn và đơn đã hoàn thành
        TxtStatOrders.Text = _allOrders.Count.ToString();
        int completedCount = _allOrders.Count(o => o.Status == OrderStatus.Completed);
        TxtStatCompletedOrders.Text = $"Đã hoàn thành: {completedCount}";

        // Tổng sản phẩm và tồn kho thấp
        TxtStatProducts.Text = _allProducts.Count.ToString();
        int lowStockCount = _allProducts.Count(i => i.StockQuantity < 5);
        TxtStatLowStock.Text = lowStockCount.ToString();

        // 5 Đơn hàng gần nhất
        var recentOrders = _allOrders.Take(5).Select(o => new OrderDisplayItem(o)).ToList();
        DgRecentOrders.ItemsSource = recentOrders;
    }

    // ================= 2. XỬ LÝ BÁN HÀNG TẠI QUẦY (POS) =================
    private void FilterPosProducts()
    {
        string query = TxtPosSearch?.Text?.Trim().ToLower() ?? string.Empty;
        var filtered = _allProducts.Where(p =>
            string.IsNullOrEmpty(query) ||
            p.Name.ToLower().Contains(query) ||
            (p.CatalogBrand != null && p.CatalogBrand.Name.ToLower().Contains(query))
        ).ToList();

        DgPosProducts.ItemsSource = filtered;
    }

    private void TxtPosSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        FilterPosProducts();
    }

    private void DgPosProducts_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DgPosProducts.SelectedItem is CatalogItem selected)
        {
            if (selected.StockQuantity <= 0)
            {
                MessageBox.Show($"Sản phẩm '{selected.Name}' đã hết hàng trong kho!", "Hết hàng", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var existing = _posCart.FirstOrDefault(c => c.ProductId == selected.Id);
            if (existing != null)
            {
                if (existing.Quantity >= selected.StockQuantity)
                {
                    MessageBox.Show($"Số lượng trong giỏ đã đạt mức tối đa trong kho ({selected.StockQuantity})!", "Cảnh báo tồn kho", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                existing.Quantity++;
            }
            else
            {
                _posCart.Add(new PosCartItem
                {
                    ProductId = selected.Id,
                    ProductName = selected.Name,
                    UnitPrice = selected.Price,
                    Quantity = 1
                });
            }

            DgPosCart.Items.Refresh();
            UpdatePosCartTotal();
        }
    }

    private void UpdatePosCartTotal()
    {
        decimal total = _posCart.Sum(c => c.Subtotal);
        TxtPosCartTotal.Text = total.ToString("N0") + " ₫";
    }

    private void BtnPosClearCart_Click(object sender, RoutedEventArgs e)
    {
        _posCart.Clear();
        UpdatePosCartTotal();
    }

    private async void BtnPosCheckout_Click(object sender, RoutedEventArgs e)
    {
        if (!_posCart.Any())
        {
            MessageBox.Show("Giỏ hàng đang trống! Vui lòng nhấp đúp vào sản phẩm để thêm vào đơn.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        string customerName = string.IsNullOrWhiteSpace(TxtPosCustomerName.Text) ? "Khách lẻ tại quầy" : TxtPosCustomerName.Text.Trim();
        string phone = string.IsNullOrWhiteSpace(TxtPosCustomerPhone.Text) ? "0901234567" : TxtPosCustomerPhone.Text.Trim();

        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();

            // Tạo danh sách OrderItems
            var orderItems = new List<OrderItem>();
            foreach (var cartItem in _posCart)
            {
                var product = await context.CatalogItems.FindAsync(cartItem.ProductId);
                if (product != null)
                {
                    // Trừ tồn kho
                    product.StockQuantity = Math.Max(0, product.StockQuantity - cartItem.Quantity);
                    orderItems.Add(new OrderItem(product.Id, product.Name, product.PictureUri ?? string.Empty, product.Price, cartItem.Quantity));
                }
            }

            // Tạo Order mới với trạng thái Completed
            var address = new Address(customerName, phone, "Mua trực tiếp tại quầy", "Hàng Bài", "Hoàn Kiếm", "TP. Hà Nội");
            var order = new Order("pos-cashier@beauty.com", address, orderItems, PaymentMethod.COD)
            {
                Status = OrderStatus.Completed,
                Note = "Đơn bán lẻ trực tiếp tại quầy POS Desktop"
            };

            context.Orders.Add(order);
            await context.SaveChangesAsync();

            decimal orderTotal = _posCart.Sum(c => c.Subtotal);
            await LogActivityAsync("Bán hàng POS", $"Hoàn tất đơn hàng POS #{order.Id} trị giá {orderTotal:N0} ₫ cho khách: {customerName}");

            MessageBox.Show($"Thanh toán thành công hóa đơn #{order.Id}!\nTổng tiền: {orderTotal:N0} ₫\nĐã trừ tồn kho và cập nhật doanh thu Dashboard.", 
                            "Thanh Toán Thành Công", MessageBoxButton.OK, MessageBoxImage.Information);

            // Làm mới giỏ và nạp lại dữ liệu
            _posCart.Clear();
            UpdatePosCartTotal();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi tạo đơn hàng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ================= 3. XỬ LÝ KHO SẢN PHẨM =================
    private void FilterCatalogProducts()
    {
        string query = TxtProductFilter?.Text?.Trim().ToLower() ?? string.Empty;
        var filtered = _allProducts.Where(p =>
            string.IsNullOrEmpty(query) ||
            p.Name.ToLower().Contains(query) ||
            (p.CatalogBrand != null && p.CatalogBrand.Name.ToLower().Contains(query)) ||
            (p.CatalogType != null && p.CatalogType.Name.ToLower().Contains(query))
        ).ToList();

        DgProducts.ItemsSource = filtered;
    }

    private void TxtProductFilter_TextChanged(object sender, TextChangedEventArgs e)
    {
        FilterCatalogProducts();
    }

    private async void BtnAddProduct_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddProductWindow { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
            MessageBox.Show("Thêm sản phẩm mới thành công! Dữ liệu đã được cập nhật vào kho hàng, quầy POS và thống kê.", 
                            "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void OpenEditProduct(int productId)
    {
        var dialog = new EditProductWindow(productId) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
            MessageBox.Show("Cập nhật thông tin sản phẩm thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void DgProducts_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DgProducts.SelectedItem is CatalogItem selected)
        {
            OpenEditProduct(selected.Id);
        }
    }

    private void BtnEditSelectedProduct_Click(object sender, RoutedEventArgs e)
    {
        if (DgProducts.SelectedItem is CatalogItem selected)
        {
            OpenEditProduct(selected.Id);
        }
        else
        {
            MessageBox.Show("Vui lòng chọn 1 sản phẩm trên bảng để chỉnh sửa!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void BtnRowEditProduct_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is int productId)
        {
            OpenEditProduct(productId);
        }
    }

    private async Task DeleteProductAsync(int productId, string productName)
    {
        var confirm = MessageBox.Show($"Bạn có chắc chắn muốn xóa sản phẩm:\n\"{productName}\" (Mã ID: #{productId})?", 
                                      "Xác nhận xóa sản phẩm", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();

            // Kiểm tra xem sản phẩm có nằm trong đơn hàng nào không
            bool hasOrders = await context.OrderItems.AnyAsync(oi => oi.CatalogItemId == productId);
            if (hasOrders)
            {
                var choice = MessageBox.Show(
                    $"Sản phẩm '{productName}' đã phát sinh đơn hàng trong quá khứ nên không thể xóa vật lý để đảm bảo toàn vẹn dữ liệu kế toán.\n\nBạn có muốn chuyển số lượng tồn kho về 0 (ngừng kinh doanh) không?",
                    "Bảo vệ dữ liệu", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (choice == MessageBoxResult.Yes)
                {
                    var item = await context.CatalogItems.FindAsync(productId);
                    if (item != null)
                    {
                        item.StockQuantity = 0;
                        await context.SaveChangesAsync();
                        await LoadDataAsync();
                        MessageBox.Show("Đã cập nhật tồn kho về 0 thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                return;
            }

            var productToDelete = await context.CatalogItems.FindAsync(productId);
            if (productToDelete != null)
            {
                context.CatalogItems.Remove(productToDelete);
                await context.SaveChangesAsync();
                await LoadDataAsync();
                MessageBox.Show($"Đã xóa vĩnh viễn sản phẩm '{productName}' khỏi kho hàng!", "Xóa thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi xóa sản phẩm: {ex.Message}", "Lỗi CSDL", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnDeleteSelectedProduct_Click(object sender, RoutedEventArgs e)
    {
        if (DgProducts.SelectedItem is CatalogItem selected)
        {
            await DeleteProductAsync(selected.Id, selected.Name);
        }
        else
        {
            MessageBox.Show("Vui lòng chọn 1 sản phẩm trên bảng để xóa!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void BtnRowDeleteProduct_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is int productId)
        {
            var product = _allProducts.FirstOrDefault(p => p.Id == productId);
            string name = product?.Name ?? $"#{productId}";
            await DeleteProductAsync(productId, name);
        }
    }

    // ================= 4. XỬ LÝ QUẢN LÝ ĐƠN HÀNG =================
    private void FilterOrders()
    {
        if (DgOrders == null) return;

        string? selectedText = (CboOrderStatusFilter.SelectedItem as ComboBoxItem)?.Content?.ToString();
        var query = _allOrders.AsEnumerable();

        if (!string.IsNullOrEmpty(selectedText) && !selectedText.Contains("Tất cả"))
        {
            if (selectedText.Contains("Hoàn thành")) query = query.Where(o => o.Status == OrderStatus.Completed);
            else if (selectedText.Contains("Chờ xác nhận")) query = query.Where(o => o.Status == OrderStatus.Pending);
            else if (selectedText.Contains("Đang giao")) query = query.Where(o => o.Status == OrderStatus.Shipping);
            else if (selectedText.Contains("Đã hủy")) query = query.Where(o => o.Status == OrderStatus.Cancelled);
        }

        DgOrders.ItemsSource = query.Select(o => new OrderDisplayItem(o)).ToList();
    }

    private void CboOrderStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        FilterOrders();
    }

    private async void OpenOrderDetail(int orderId)
    {
        var dialog = new OrderDetailWindow(orderId) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
        }
    }

    private void DgOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DgOrders.SelectedItem is OrderDisplayItem selected)
        {
            OpenOrderDetail(selected.Id);
        }
    }

    private void BtnViewOrderDetail_Click(object sender, RoutedEventArgs e)
    {
        if (DgOrders.SelectedItem is OrderDisplayItem selected)
        {
            OpenOrderDetail(selected.Id);
        }
        else
        {
            MessageBox.Show("Vui lòng chọn 1 đơn hàng để xem chi tiết!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async Task UpdateQuickOrderStatusAsync(OrderStatus newStatus, string actionName)
    {
        if (DgOrders.SelectedItem is not OrderDisplayItem selected)
        {
            MessageBox.Show($"Vui lòng chọn 1 đơn hàng trên danh sách để {actionName}!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();

            var order = await context.Orders.FindAsync(selected.Id);
            if (order != null)
            {
                order.Status = newStatus;
                await context.SaveChangesAsync();
                await LoadDataAsync();
                MessageBox.Show($"Đã chuyển đơn hàng #{selected.Id} sang trạng thái [{newStatus}]!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi cập nhật trạng thái: {ex.Message}", "Lỗi CSDL", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnQuickShipping_Click(object sender, RoutedEventArgs e)
    {
        await UpdateQuickOrderStatusAsync(OrderStatus.Shipping, "chuyển sang đang giao hàng");
    }

    private async void BtnQuickComplete_Click(object sender, RoutedEventArgs e)
    {
        await UpdateQuickOrderStatusAsync(OrderStatus.Completed, "hoàn thành đơn hàng");
    }

    private async void BtnQuickCancel_Click(object sender, RoutedEventArgs e)
    {
        await UpdateQuickOrderStatusAsync(OrderStatus.Cancelled, "hủy đơn hàng");
    }

    // ================= 5. ĐIỀU HƯỚNG TAB TRÊN SIDEBAR =================
    private void SwitchTab(string tabTag)
    {
        TabDashboard.Visibility = tabTag == "Dashboard" ? Visibility.Visible : Visibility.Collapsed;
        TabPos.Visibility = tabTag == "Pos" ? Visibility.Visible : Visibility.Collapsed;
        TabProducts.Visibility = tabTag == "Products" ? Visibility.Visible : Visibility.Collapsed;
        TabOrders.Visibility = tabTag == "Orders" ? Visibility.Visible : Visibility.Collapsed;
        TabCustomers.Visibility = tabTag == "Customers" ? Visibility.Visible : Visibility.Collapsed;
        TabAccounts.Visibility = tabTag == "Accounts" ? Visibility.Visible : Visibility.Collapsed;

        switch (tabTag)
        {
            case "Dashboard":
                TxtPageTitle.Text = "Tổng quan Cửa hàng";
                TxtPageSubtitle.Text = "Theo dõi doanh thu, số lượng đơn hàng và tình trạng kho mỹ phẩm";
                break;
            case "Pos":
                TxtPageTitle.Text = "Bán Hàng Tại Quầy (POS)";
                TxtPageSubtitle.Text = "Nhấp đúp chuột vào mỹ phẩm bên trái để thêm vào hóa đơn thanh toán";
                break;
            case "Products":
                TxtPageTitle.Text = "Kho Mỹ Phẩm Chính Hãng";
                TxtPageSubtitle.Text = "Quản lý danh sách, giá cả và số lượng tồn kho sản phẩm";
                break;
            case "Orders":
                TxtPageTitle.Text = "Quản Lý Đơn Hàng";
                TxtPageSubtitle.Text = "Tra cứu tiến độ giao hàng và doanh thu từng đơn của khách";
                break;
            case "Customers":
                TxtPageTitle.Text = "Quản Lý Khách Hàng";
                TxtPageSubtitle.Text = "Danh bạ khách hàng thân thiết, lịch sử mua hàng và phân hạng thành viên";
                break;
            case "Accounts":
                TxtPageTitle.Text = "Quản Lý Tài Khoản & Nhật Ký";
                TxtPageSubtitle.Text = "Quản lý danh sách người dùng, cấp quyền truy cập và theo dõi nhật ký hoạt động";
                UpdateAccounts();
                UpdateActivityLogs();
                break;
        }
    }

    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tabTag)
        {
            SwitchTab(tabTag);
        }
    }

    // ================= 6. XỬ LÝ KHÁCH HÀNG =================
    private void UpdateCustomers()
    {
        var grouped = _allOrders
            .Where(o => o.ShipToAddress != null && !string.IsNullOrWhiteSpace(o.ShipToAddress.PhoneNumber))
            .GroupBy(o => o.ShipToAddress.PhoneNumber)
            .Select((g, idx) =>
            {
                var first = g.First();
                decimal totalSpent = g.Where(o => o.Status == OrderStatus.Completed).Sum(o => o.TotalPrice);
                string tier = totalSpent >= 1_500_000 ? "🌟 VIP Kim Cương" : (totalSpent >= 500_000 ? "💎 Khách Thân Thiết" : "🌸 Khách Mới");
                string fullAddr = string.Join(", ", new[] { first.ShipToAddress.Street, first.ShipToAddress.Ward, first.ShipToAddress.District, first.ShipToAddress.City }.Where(s => !string.IsNullOrWhiteSpace(s)));
                return new CustomerDisplayItem
                {
                    Index = idx + 1,
                    Name = first.ShipToAddress.ReceiverName,
                    Phone = g.Key,
                    Address = string.IsNullOrWhiteSpace(fullAddr) ? "Mua tại quầy" : fullAddr,
                    TotalOrders = g.Count(),
                    TotalSpent = totalSpent,
                    CustomerTier = tier
                };
            }).OrderByDescending(c => c.TotalSpent).ToList();

        _allCustomers = grouped;
        FilterCustomers();
    }

    private void FilterCustomers()
    {
        if (DgCustomers == null) return;
        string query = TxtCustomerFilter?.Text?.Trim().ToLower() ?? string.Empty;
        var filtered = _allCustomers.Where(c =>
            string.IsNullOrEmpty(query) ||
            c.Name.ToLower().Contains(query) ||
            c.Phone.ToLower().Contains(query) ||
            c.Address.ToLower().Contains(query)
        ).ToList();

        DgCustomers.ItemsSource = filtered;
    }

    private void TxtCustomerFilter_TextChanged(object sender, TextChangedEventArgs e)
    {
        FilterCustomers();
    }

    private void BtnRefreshCustomers_Click(object sender, RoutedEventArgs e)
    {
        UpdateCustomers();
        MessageBox.Show("Đã làm mới danh bạ khách hàng!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ================= 7. XUẤT EXCEL & ĐĂNG XUẤT =================
    private async void BtnExportExcel_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var saveDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Excel CSV (*.csv)|*.csv|All Files (*.*)|*.*",
                FileName = $"BaoCao_BeautyStore_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                Title = "Lưu Báo Cáo Doanh Thu & Kho Hàng"
            };

            if (saveDialog.ShowDialog() == true)
            {
                using var writer = new System.IO.StreamWriter(saveDialog.FileName, false, System.Text.Encoding.UTF8);
                writer.WriteLine("sep=,");
                writer.WriteLine("=== BÁO CÁO TỔNG QUAN BEAUTYSTORE ===");
                writer.WriteLine($"Ngày xuất báo cáo: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
                writer.WriteLine($"Người xuất: {_currentUserDisplayName} ({_currentUserEmail})");
                writer.WriteLine();
                writer.WriteLine($"Tổng doanh thu hoàn thành: {TxtStatRevenue.Text}");
                writer.WriteLine($"Tổng số đơn hàng: {TxtStatOrders.Text}");
                writer.WriteLine($"Tổng số sản phẩm trong kho: {TxtStatProducts.Text}");
                writer.WriteLine($"Cảnh báo tồn kho thấp (<5): {TxtStatLowStock.Text}");
                writer.WriteLine();
                writer.WriteLine("=== DANH SÁCH SẢN PHẨM TRONG KHO ===");
                writer.WriteLine("ID,Tên Mỹ Phẩm,Thương Hiệu,Loại Sản Phẩm,Giá Bán (VNĐ),Giá Gốc (VNĐ),Tồn Kho,Loại Da");

                foreach (var p in _allProducts)
                {
                    string brand = p.CatalogBrand?.Name ?? "";
                    string type = p.CatalogType?.Name ?? "";
                    string cleanName = p.Name.Replace(",", " ");
                    writer.WriteLine($"{p.Id},{cleanName},{brand},{type},{p.Price},{p.OriginalPrice},{p.StockQuantity},{p.SkinType}");
                }

                await LogActivityAsync("Xuất báo cáo", $"Xuất báo cáo doanh thu và kho hàng sang file Excel: {System.IO.Path.GetFileName(saveDialog.FileName)}");

                MessageBox.Show($"Xuất báo cáo Excel thành công!\nĐường dẫn: {saveDialog.FileName}", 
                                "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi xuất file Excel: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show("Bạn có chắc chắn muốn đăng xuất khỏi tài khoản hiện tại không?", 
                                      "Xác nhận đăng xuất", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm == MessageBoxResult.Yes)
        {
            var loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }
    }

    private async void BtnRefreshAll_Click(object sender, RoutedEventArgs e)
    {
        await LoadDataAsync();
        MessageBox.Show("Dữ liệu đã được đồng bộ mới nhất từ CSDL SQL Server!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ================= 8. XỬ LÝ QUẢN LÝ TÀI KHOẢN & NHẬT KÝ =================
    private async Task LogActivityAsync(string action, string details)
    {
        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
            var log = new ActivityLog(_currentUserEmail, _currentUserDisplayName, action, details);
            context.ActivityLogs.Add(log);
            await context.SaveChangesAsync();

            UpdateActivityLogs();
        }
        catch
        {
            // Bỏ qua lỗi ghi nhật ký ngầm
        }
    }

    private void UpdateAccounts()
    {
        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
            var accounts = context.UserAccounts.OrderBy(u => u.Id).ToList();

            _allAccounts = accounts.Select(u => new AccountDisplayItem
            {
                Id = u.Id,
                UserName = u.UserName,
                FullName = u.FullName,
                Role = u.RoleDisplayName,
                PhoneNumber = u.PhoneNumber,
                Email = u.Email,
                IsActive = u.IsActive
            }).ToList();

            if (DgAccounts != null)
            {
                DgAccounts.ItemsSource = _allAccounts;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi tải danh sách tài khoản: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void UpdateActivityLogs()
    {
        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
            var logs = context.ActivityLogs.OrderByDescending(l => l.Timestamp).Take(50).ToList();

            _allActivityLogs = logs.Select(l => new ActivityLogDisplayItem
            {
                Id = l.Id,
                UserName = l.UserName,
                UserDisplayName = string.IsNullOrWhiteSpace(l.UserDisplayName) ? l.UserName : l.UserDisplayName,
                Action = l.Action,
                Details = l.Details,
                Timestamp = l.Timestamp
            }).ToList();

            if (IcActivityLogs != null)
            {
                IcActivityLogs.ItemsSource = _allActivityLogs;
            }
        }
        catch
        {
            // Bỏ qua lỗi hiển thị log
        }
    }

    private async void BtnAddAccount_Click(object sender, RoutedEventArgs e)
    {
        var addDialog = new AddAccountWindow();
        addDialog.Owner = this;
        if (addDialog.ShowDialog() == true && addDialog.CreatedAccount != null)
        {
            var created = addDialog.CreatedAccount;
            UpdateAccounts();
            await LogActivityAsync("Cấp tài khoản", $"Cấp tài khoản mới: '{created.UserName}' ({created.FullName}) với vai trò {created.Role}");
            MessageBox.Show($"Đã cấp tài khoản '{created.UserName}' thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void BtnToggleLockAccount_Click(object sender, RoutedEventArgs e)
    {
        if (DgAccounts.SelectedItem is not AccountDisplayItem selected)
        {
            MessageBox.Show("Vui lòng chọn một tài khoản từ danh sách để Khóa hoặc Mở khóa!", "Chưa chọn tài khoản", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (selected.UserName.ToLower() == "admin" || selected.UserName.ToLower() == _currentUserEmail.ToLower())
        {
            MessageBox.Show("Không thể khóa tài khoản Quản trị viên chính đang đăng nhập!", "Cảnh báo bảo mật", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
            var acc = context.UserAccounts.FirstOrDefault(u => u.Id == selected.Id);
            if (acc != null)
            {
                acc.IsActive = !acc.IsActive;
                await context.SaveChangesAsync();

                string actionName = acc.IsActive ? "Mở khóa tài khoản" : "Khóa tài khoản";
                string details = $"{actionName}: '{acc.UserName}' ({acc.FullName})";
                await LogActivityAsync(actionName, details);

                UpdateAccounts();
                MessageBox.Show($"Đã {actionName.ToLower()} '{acc.UserName}' thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi cập nhật trạng thái tài khoản: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnChangeAccountPassword_Click(object sender, RoutedEventArgs e)
    {
        if (DgAccounts.SelectedItem is not AccountDisplayItem selected)
        {
            MessageBox.Show("Vui lòng chọn một tài khoản để đổi mật khẩu!", "Chưa chọn tài khoản", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
            var acc = context.UserAccounts.FirstOrDefault(u => u.Id == selected.Id);
            if (acc != null)
            {
                var changeDialog = new ChangePasswordWindow(acc);
                changeDialog.Owner = this;
                if (changeDialog.ShowDialog() == true)
                {
                    await LogActivityAsync("Đổi mật khẩu", $"Đổi mật khẩu cho tài khoản '{acc.UserName}'");
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnDeleteAccount_Click(object sender, RoutedEventArgs e)
    {
        if (DgAccounts.SelectedItem is not AccountDisplayItem selected)
        {
            MessageBox.Show("Vui lòng chọn tài khoản muốn xóa!", "Chưa chọn tài khoản", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (selected.UserName.ToLower() == "admin" || selected.UserName.ToLower() == _currentUserEmail.ToLower())
        {
            MessageBox.Show("Không thể xóa tài khoản Quản trị viên đang sử dụng!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var confirm = MessageBox.Show($"Bạn có chắc chắn muốn xóa vĩnh viễn tài khoản '{selected.UserName}' ({selected.FullName}) không?", 
                                      "Xác nhận xóa tài khoản", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm == MessageBoxResult.Yes)
        {
            try
            {
                using var scope = App.ServiceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
                var acc = context.UserAccounts.FirstOrDefault(u => u.Id == selected.Id);
                if (acc != null)
                {
                    context.UserAccounts.Remove(acc);
                    await context.SaveChangesAsync();

                    await LogActivityAsync("Xóa tài khoản", $"Xóa tài khoản: '{selected.UserName}' ({selected.FullName})");
                    UpdateAccounts();
                    MessageBox.Show($"Đã xóa tài khoản '{selected.UserName}' thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi xóa tài khoản: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void BtnRefreshAccounts_Click(object sender, RoutedEventArgs e)
    {
        UpdateAccounts();
        MessageBox.Show("Đã làm mới danh sách tài khoản!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnRefreshActivityLogs_Click(object sender, RoutedEventArgs e)
    {
        UpdateActivityLogs();
    }

    private async void BtnClearActivityLogs_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show("Bạn có chắc chắn muốn dọn sạch toàn bộ nhật ký hoạt động không?", 
                                      "Xác nhận xóa nhật ký", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm == MessageBoxResult.Yes)
        {
            try
            {
                using var scope = App.ServiceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
                context.ActivityLogs.RemoveRange(context.ActivityLogs);
                await context.SaveChangesAsync();

                await LogActivityAsync("Dọn dẹp nhật ký", "Admin đã dọn sạch lịch sử nhật ký hoạt động cũ");
                UpdateActivityLogs();
                MessageBox.Show("Đã xóa sạch nhật ký hoạt động!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

// Model hiển thị bảng tài khoản
public class AccountDisplayItem
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public string StatusText => IsActive ? "Hoạt động" : "Đã khóa";

    public Brush RoleBadgeBackground => Role switch
    {
        "Admin" => new SolidColorBrush(Color.FromRgb(243, 232, 255)),
        "QuanLyKho" or "Manager" => new SolidColorBrush(Color.FromRgb(254, 243, 199)),
        "ThuNgan" or "Cashier" => new SolidColorBrush(Color.FromRgb(209, 250, 229)),
        _ => new SolidColorBrush(Color.FromRgb(241, 245, 249))
    };

    public Brush RoleBadgeForeground => Role switch
    {
        "Admin" => new SolidColorBrush(Color.FromRgb(126, 34, 206)),
        "QuanLyKho" or "Manager" => new SolidColorBrush(Color.FromRgb(180, 83, 9)),
        "ThuNgan" or "Cashier" => new SolidColorBrush(Color.FromRgb(4, 120, 87)),
        _ => new SolidColorBrush(Color.FromRgb(71, 85, 105))
    };

    public Brush StatusBadgeBackground => IsActive
        ? new SolidColorBrush(Color.FromRgb(220, 252, 231))
        : new SolidColorBrush(Color.FromRgb(254, 226, 226));

    public Brush StatusBadgeForeground => IsActive
        ? new SolidColorBrush(Color.FromRgb(22, 101, 52))
        : new SolidColorBrush(Color.FromRgb(185, 28, 28));
}

// Model hiển thị thẻ nhật ký hoạt động
public class ActivityLogDisplayItem
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserDisplayName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string FormattedTimestamp => Timestamp.ToString("dd/MM/yyyy HH:mm");
}

// Model hỗ trợ hiển thị danh bạ khách hàng
public class CustomerDisplayItem
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int TotalOrders { get; set; }
    public decimal TotalSpent { get; set; }
    public string FormattedTotalSpent => TotalSpent.ToString("N0") + " ₫";
    public string CustomerTier { get; set; } = "🌸 Khách Mới";
}

// Model hỗ trợ hiển thị giỏ hàng bán lẻ POS
public class PosCartItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal Subtotal => UnitPrice * Quantity;
    public string FormattedSubtotal => Subtotal.ToString("N0") + " ₫";
}

// Model hỗ trợ hiển thị danh sách đơn hàng
public class OrderDisplayItem
{
    public OrderDisplayItem(Order o)
    {
        Id = o.Id;
        ShipToAddress = o.ShipToAddress;
        PaymentMethod = o.PaymentMethod.ToString();
        TotalPrice = o.TotalPrice;
        Status = o.Status;
        OrderDate = o.OrderDate;
    }

    public int Id { get; set; }
    public Address ShipToAddress { get; set; }
    public string PaymentMethod { get; set; }
    public decimal TotalPrice { get; set; }
    public string FormattedTotalPrice => TotalPrice.ToString("N0") + " ₫";
    public OrderStatus Status { get; set; }
    public string StatusText => Status switch
    {
        OrderStatus.Pending => "Chờ xác nhận",
        OrderStatus.Confirmed => "Đã xác nhận",
        OrderStatus.Shipping => "Đang giao",
        OrderStatus.Completed => "Hoàn thành",
        OrderStatus.Cancelled => "Đã hủy",
        _ => Status.ToString()
    };
    public DateTimeOffset OrderDate { get; set; }
    public string FormattedOrderDate => OrderDate.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
}
