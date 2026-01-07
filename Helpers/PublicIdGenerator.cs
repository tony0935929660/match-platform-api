using System.Security.Cryptography;

namespace MatchPlatformApi.Helpers;

/// <summary>
/// 生成純數字 Public ID 用於邀請連結等公開場景
/// 支援不同長度的 ID 生成
/// </summary>
public static class PublicIdGenerator
{
    /// <summary>
    /// 生成指定長度的純數字 Public ID
    /// </summary>
    /// <param name="length">ID 長度（例如：6 或 8）</param>
    /// <returns>指定長度的數字字串（例如：6碼 -> 123456，8碼 -> 12345678）</returns>
    public static string Generate(int length = 8)
    {
        if (length <= 0 || length > 10)
        {
            throw new ArgumentException("Length must be between 1 and 10", nameof(length));
        }

        var maxValue = (int)Math.Pow(10, length);
        var randomNumber = RandomNumberGenerator.GetInt32(0, maxValue);
        return randomNumber.ToString($"D{length}"); // D{length} 表示補零到指定位數
    }

    /// <summary>
    /// 生成唯一的 Public ID（帶重試機制）
    /// </summary>
    /// <param name="checkExists">檢查 ID 是否已存在的函數</param>
    /// <param name="length">ID 長度（例如：6 或 8）</param>
    /// <param name="maxRetries">最大重試次數</param>
    /// <returns>唯一的 Public ID</returns>
    public static async Task<string> GenerateUniqueAsync(
        Func<string, Task<bool>> checkExists,
        int length = 8,
        int maxRetries = 10)
    {
        for (int i = 0; i < maxRetries; i++)
        {
            var publicId = Generate(length);
            
            if (!await checkExists(publicId))
            {
                return publicId;
            }
        }

        throw new InvalidOperationException($"Failed to generate unique Public ID after {maxRetries} attempts");
    }
}
