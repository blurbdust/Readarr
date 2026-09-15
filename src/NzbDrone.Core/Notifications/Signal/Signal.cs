namespace NzbDrone.Core.Notifications.Signal
{
    public class Signal : TitleAndMessageNotificationBase<SignalSettings>
    {
        public Signal(ISignalProxy proxy)
            : base(proxy)
        {
        }

        public override string Name => "Signal";
        public override string Link => "https://signal.org/";
    }
}
