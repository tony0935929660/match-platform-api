using System.ComponentModel;

namespace MatchPlatformApi.Enums;

public enum Area
{
    [Description("北北基")]
    NorthTaipei = 1,
    
    [Description("桃竹苗")]
    TaoyuanHsinchuMiaoli = 2,
    
    [Description("中彰投")]
    CentralTaiwan = 3,
    
    [Description("雲嘉南")]
    YunlinChiayiTainan = 4,
    
    [Description("高屏區")]
    KaohsiungPingtung = 5,
    
    [Description("宜花東")]
    YilanHualienTaitung = 6
}
