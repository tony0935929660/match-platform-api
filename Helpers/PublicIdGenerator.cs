using System.Security.Cryptography;

namespace MatchPlatformApi.Helpers;

/// <summary>
/// 生成 8 碼純數字 Public ID 用於邀請連結等公開場景
/// 範圍：00000000 ~ 99999999（1億種組合）
/// </summary>
public static class PublicIdGenerator
{
    private const int DefaultLength = 8;
    private const int MinValue = 0;
    private const int MaxValue = 100000000; // 10^8

    /// <summary>
    /// 生成 8 碼純數字 Public ID
    /// </summary>
    /// <returns>8 位數字字串（例如：12345678）</returns>
    public static string Generate()
    {
        var randomNumber = RandomNumberGenerator.GetInt32(MinValue, MaxValue);
        return randomNumber.ToString("D8"); // D8 表示補零到 8 位
    }

    /// <summary>
    /// 生成唯一的 Public ID（帶重試機制）
    /// </summary>
    /// <param name="checkExists">檢查 ID 是否已存在的函數</param>
    /// <param name="maxRetries">最大重試次數</param>
    /// <returns>唯一的 Public ID</returns>
    public static async Task<string> GenerateUniqueAsync(
        Func<string, Task<bool>> checkExists,
        int maxRetries = 10)
    {
        for (int i = 0; i < maxRetries; i++)
        {
            var publicId = Generate();
            
            if (!await checkExists(publicId))
            {
                return publicId;
            }
        }

        throw new InvalidOperationException($"Failed to generate unique Public ID after {maxRetries} attempts");
    }
}
