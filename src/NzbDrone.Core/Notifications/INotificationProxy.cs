using FluentValidation.Results;

namespace NzbDrone.Core.Notifications
{
    /// <summary>
    /// A notification service that takes nothing richer than a title and a message body.
    /// </summary>
    /// <remarks>
    /// Providers whose proxy fits this shape can derive from
    /// <see cref="TitleAndMessageNotificationBase{TSettings}"/> instead of repeating an
    /// identical set of event handlers.
    /// </remarks>
    public interface INotificationProxy<TSettings>
    {
        void SendNotification(string title, string message, TSettings settings);

        ValidationFailure Test(TSettings settings);
    }
}
