using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;

partial class Hub
{
    const string Digest = "6a4afb069b305e572ef8a24a82427f9d92b45d8e3d20c07b86aae35b2490d392";
    const string SourceUrl =
        "https://github.com/xeodou/xiaomi-home-cli/releases/download/v0.2.0/xiaomi-home-cli-windows-amd64.exe";
    string ConnectorPath
    {
        get {
            return Path.Combine(Path.GetDirectoryName(vault), "xiaomi-home-cli.exe");
        }
    }
    static bool Verified(string path)
    {
        using (var sha = SHA256.Create()) using (var f = File.OpenRead(path)) return BitConverter
                .ToString(sha.ComputeHash(f))
                .Replace("-", "")
                .ToLowerInvariant() == Digest;
    }
    Task<bool> EnsureConnector(){return PrepareConnector(w,ConnectorPath,Say);}
    internal static async Task<bool> PrepareConnector(Window w,string path,Action<string> Say)
    {
        if (File.Exists(path) && Verified(path))
            return true;
        if (MessageBox.Show(
                w,
                "Để đăng nhập, CleanHub cần tải xiaomi-home-cli 0.2.0 từ github.com/xeodou/xiaomi-home-cli (khoảng 7 " +
                "MB). Công cụ này xử lý phiên đăng nhập và có thể đọc danh sách thiết bị. Tiếp tục?",
                "CleanHub · Công cụ bên thứ ba", MessageBoxButton.YesNo, MessageBoxImage.Question,
                MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            Say("Đã hủy tải. Bạn vẫn có thể dùng mô phỏng.");
            return false;
        }
        Say("Đang tải và kiểm tra công cụ đăng nhập…");
        string pending = path + ".download";
        try
        {
            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.UserAgent] = "CleanHub/0.2";
                await client.DownloadFileTaskAsync(new Uri(SourceUrl), pending);
            }
            if (!Verified(pending))
                throw new InvalidDataException();
            if (File.Exists(path))
                File.Replace(pending, path, null);
            else
                File.Move(pending, path);
            return true;
        }
        catch
        {
            Say("Không tải hoặc xác minh được công cụ. Kiểm tra kết nối GitHub và thử lại.");
            return false;
        }
        finally
        {
            if (File.Exists(pending))
                File.Delete(pending);
        }
    }
}
