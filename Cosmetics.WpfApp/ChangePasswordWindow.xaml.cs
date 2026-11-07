using System;
using System.Windows;
using Cosmetics.ApplicationCore.Entities;
using Cosmetics.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Cosmetics.WpfApp;

public partial class ChangePasswordWindow : Window
{
    private readonly UserAccount _account;

    public ChangePasswordWindow(UserAccount account)
    {
        InitializeComponent();
        _account = account;
        TxtAccountInfo.Text = $"Tài khoản: {_account.UserName} ({_account.FullName} - {_account.Role})";
        TxtNewPassword.Password = "P@ssword123";
        TxtConfirmPassword.Password = "P@ssword123";
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        string newPass = TxtNewPassword.Password.Trim();
        string confirmPass = TxtConfirmPassword.Password.Trim();

        if (string.IsNullOrWhiteSpace(newPass))
        {
            MessageBox.Show("Vui lòng nhập mật khẩu mới!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtNewPassword.Focus();
            return;
        }

        if (newPass != confirmPass)
        {
            MessageBox.Show("Mật khẩu xác nhận không khớp!", "Lỗi xác nhận", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtConfirmPassword.Focus();
            return;
        }

        try
        {
            using var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
            var acc = context.UserAccounts.FirstOrDefault(u => u.Id == _account.Id);
            if (acc != null)
            {
                acc.Password = newPass;
                context.SaveChanges();
            }

            MessageBox.Show($"Đã đổi mật khẩu thành công cho tài khoản '{_account.UserName}'!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi đổi mật khẩu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
