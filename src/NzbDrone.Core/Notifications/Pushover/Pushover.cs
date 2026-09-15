namespace NzbDrone.Core.Notifications.Pushover
{
    public class Pushover : TitleAndMessageNotificationBase<PushoverSettings>
    {
        public Pushover(IPushoverProxy proxy)
            : base(proxy)
        {
        }

        public override string Name => "Pushover";
        public override string Link => "https://pushover.net/";
    }
}
