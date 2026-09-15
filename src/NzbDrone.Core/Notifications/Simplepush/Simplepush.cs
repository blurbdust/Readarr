namespace NzbDrone.Core.Notifications.Simplepush
{
    public class Simplepush : TitleAndMessageNotificationBase<SimplepushSettings>
    {
        public Simplepush(ISimplepushProxy proxy)
            : base(proxy)
        {
        }

        public override string Name => "Simplepush";
        public override string Link => "https://simplepush.io/";
    }
}
