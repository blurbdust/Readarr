namespace NzbDrone.Core.Notifications.Telegram
{
    public class Telegram : TitleAndMessageNotificationBase<TelegramSettings>
    {
        public Telegram(ITelegramProxy proxy)
            : base(proxy)
        {
        }

        public override string Name => "Telegram";
        public override string Link => "https://telegram.org/";
    }
}
