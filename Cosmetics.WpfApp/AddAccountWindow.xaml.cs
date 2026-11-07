using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Cosmetics.ApplicationCore.Entities;
using Cosmetics.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Cosmetics.WpfApp;

public partial class AddAccountWindow : Window
{
    public UserAccount? CreatedAccount { get; private set; }

    public AddAccountWindow()
    {
        InitializeComponent();
        TxtPassword.Password = "P@ssword123";
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        string userName = TxtUserName.Text.Trim();
        string fullName = TxtFullName.Text.Trim();
        string phone = TxtPhone.Text.Trim();
        string email = TxtEmail.Text.Trim();
        string password = TxtPassword.Password.Trim();

        if (string.IsNullOrWhiteSpace(userName))
        {
            MessageBox.Show("Vui lòng nhập Tên đăng nhập!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtUserName.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            MessageBox.Show("Vui lòng nhập Họ và tên!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtFullName.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Vui lòng nhập Mật khẩu cho tài khoản!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtPassword.Focus();
            return;
        }

        string role = "ThuNgan";
        if (CboRole.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            role = tag;
        }

        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();

            // Kiểm tra trùng username
            if (context.UserAccounts.Any(u => u.UserName.ToLower() == userName.ToLower()))
            {
                MessageBox.Show($"Tên đăng nhập '{userName}' đã tồn tại trong hệ thống! Vui lòng chọn tên khác.", 
                                "Trùng tên đăng nhập", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtUserName.Focus();
                return;
            }

            var newAccount = new UserAccount(userName, fullName, role, phone, email, password);
            context.UserAccounts.Add(newAccount);
            context.SaveChanges();

            CreatedAccount = newAccount;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi lưu tài khoản: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
