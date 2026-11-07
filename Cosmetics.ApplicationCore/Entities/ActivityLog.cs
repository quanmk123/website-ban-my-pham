using System;

namespace Cosmetics.ApplicationCore.Entities;

/// <summary>
/// Thực thể lưu vết Nhật ký hoạt động của hệ thống (Audit / Activity Log).
/// </summary>
public class ActivityLog : BaseEntity
{
    public string UserName { get; set; } = string.Empty;
    public string UserDisplayName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;

    public ActivityLog() { }

    public ActivityLog(string userName, string userDisplayName, string action, string details)
    {
        UserName = userName;
        UserDisplayName = userDisplayName;
        Action = action;
        Details = details;
        Timestamp = DateTime.Now;
    }
}
