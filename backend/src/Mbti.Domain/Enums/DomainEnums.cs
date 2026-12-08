namespace Mbti.Domain.Enums;

public enum ProductType
{
    PersonalDeepReport = 1,
    CoupleCompatibilityReport = 2,
    PersonalPlusCoupleBundle = 3,
    AttachmentDeepReport = 4,
    AiStrategistPack20 = 5,
    AllAccessPass30Days = 6
}

public enum OrderStatus
{
    Pending = 0,
    Paid = 1,
    Refunded = 2
}

public enum PayChannel
{
    Mock = 0,
    WeChatH5 = 1,
    WeChatNative = 2,
    Alipay = 3,
    RedeemCode = 4,
    BundleVoucher = 5,
    LantuWxNative = 6,
    LantuWxH5 = 7
}
