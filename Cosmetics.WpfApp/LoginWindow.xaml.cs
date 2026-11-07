using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Cosmetics.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Cosmetics.WpfApp;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        Loaded += LoginWindow_Loaded;
    }

    private void LoginWindow_Loaded(object sender, RoutedEventArgs e)
    {
        TxtPassword.Password = "P@ssword123";
    }

    private void BtnQuickRole_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string role)
        {
            switch (role)
            {
                case "Admin":
                    TxtEmail.Text = "admin";
                    TxtPassword.Password = "P@ssword123";
                    CboRole.SelectedIndex = 0;
                    break;
                case "Manager":
                    TxtEmail.Text = "kho1";
                    TxtPassword.Password = "P@ssword123";
                    CboRole.SelectedIndex = 1;
                    break;
                case "Cashier":
                    TxtEmail.Text = "thungan1";
                    TxtPassword.Password = "P@ssword123";
                    CboRole.SelectedIndex = 2;
                    break;
            }
        }
    }

    private void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        string email = TxtEmail.Text.Trim();
        string password = TxtPassword.Password.Trim();

        if (string.IsNullOrWhiteSpace(email))
        {
            MessageBox.Show("Vui lòng nhập tên đăng nhập hoặc Email!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtEmail.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Vui lòng nhập mật khẩu đăng nhập!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtPassword.Focus();
            return;
        }

        string role = "Admin";
        string roleDisplayName = "Chủ cửa hàng (Admin)";

        if (CboRole.SelectedItem is ComboBoxItem selectedItem && selectedItem.Tag is string tag)
        {
            role = tag;
            roleDisplayName = role switch
            {
                "Admin" => "Chủ cửa hàng (Admin)",
                "Manager" => "Quản lý kho (Manager)",
                "Cashier" => "Thu ngân bán lẻ (Cashier)",
                _ => "Người dùng"
            };
        }

        // Kiểm tra đối chiếu với CSDL tài khoản UserAccounts
        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
            var acc = context.UserAccounts.FirstOrDefault(u => 
                u.UserName.ToLower() == email.ToLower() || (u.Email != null && u.Email.ToLower() == email.ToLower()));

            if (acc != null)
            {
                if (!acc.IsActive)
                {
                    MessageBox.Show($"Tài khoản '{acc.UserName}' ({acc.FullName}) hiện đang bị KHÓA bởi Quản trị viên!\nVui lòng liên hệ Admin để được mở lại.", 
                                    "Tài khoản bị khóa", MessageBoxButton.OK, MessageBoxImage.Stop);
                    return;
                }

                if (!string.IsNullOrWhiteSpace(acc.Password) && acc.Password != password)
                {
                    MessageBox.Show("Mật khẩu đăng nhập không chính xác!", "Sai mật khẩu", MessageBoxButton.OK, MessageBoxImage.Error);
                    TxtPassword.Focus();
                    return;
                }

                // Cập nhật thông tin phân quyền từ CSDL
                role = acc.Role switch
                {
                    "Admin" => "Admin",
                    "QuanLyKho" or "Manager" => "Manager",
                    "ThuNgan" or "Cashier" => "Cashier",
                    _ => acc.Role
                };

                roleDisplayName = role switch
                {
                    "Admin" => $"{acc.FullName} (Admin)",
                    "Manager" => $"{acc.FullName} (Quản lý kho)",
                    "Cashier" => $"{acc.FullName} (Thu ngân POS)",
                    _ => $"{acc.FullName} ({role})"
                };

                email = acc.UserName;
            }
        }
        catch
        {
            // Bỏ qua lỗi kết nối CSDL và tiếp tục với thông tin mặc định
        }

        // Mở MainWindow truyền thông tin phân quyền
        var mainWindow = new MainWindow(role, roleDisplayName, email);
        mainWindow.Show();

        // Đóng cửa sổ Login
        this.Close();
    }
}

