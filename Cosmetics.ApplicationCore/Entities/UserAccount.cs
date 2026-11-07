using System;

namespace Cosmetics.ApplicationCore.Entities;

/// <summary>
/// Quản lý thông tin tài khoản người dùng nội bộ và phân quyền hệ thống (Dành cho Admin).
/// </summary>
public class UserAccount : BaseEntity
{
    public string UserName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "ThuNgan"; // Admin, QuanLyKho, ThuNgan, Customer
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = "P@ssword123";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string StatusText => IsActive ? "Hoạt động" : "Đã khóa";
    
    public string RoleDisplayName => Role switch
    {
        "Admin" => "Admin",
        "QuanLyKho" or "Manager" => "QuanLyKho",
        "ThuNgan" or "Cashier" => "ThuNgan",
        _ => Role
    };

    public UserAccount() { }

    public UserAccount(string userName, string fullName, string role, string phoneNumber, string email, string password = "P@ssword123")
    {
        UserName = userName;
        FullName = fullName;
        Role = role;
        PhoneNumber = phoneNumber;
        Email = email;
        Password = password;
        IsActive = true;
        CreatedAt = DateTime.Now;
    }
}
