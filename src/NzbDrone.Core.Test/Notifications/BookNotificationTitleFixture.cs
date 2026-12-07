using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Discord;
using NzbDrone.Core.Notifications.Discord.Payloads;
using NzbDrone.Core.Notifications.Slack;
using NzbDrone.Core.Notifications.Slack.Payloads;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Notifications
{
    [TestFixture]
    public class BookNotificationTitleFixture : CoreTest
    {
        private static Book CreateBook()
        {
            return new Book
            {
                Title = "Example Book",
                Author = new Author { Name = "Example Author" }
            };
        }

        private static Discord CreateDiscord(System.Action<DiscordPayload> capture)
        {
            var proxy = new Mock<IDiscordProxy>();
            proxy.Setup(p => p.SendPayload(It.IsAny<DiscordPayload>(), It.IsAny<DiscordSettings>()))
                 .Callback<DiscordPayload, DiscordSettings>((payload, _) => capture(payload));

            return new Discord(proxy.Object)
            {
                Definition = new NotificationDefinition { Settings = new DiscordSettings() }
            };
        }

        private static Slack CreateSlack(System.Action<SlackPayload> capture)
        {
            var proxy = new Mock<ISlackProxy>();
            proxy.Setup(p => p.SendPayload(It.IsAny<SlackPayload>(), It.IsAny<SlackSettings>()))
                 .Callback<SlackPayload, SlackSettings>((payload, _) => capture(payload));

            return new Slack(proxy.Object)
            {
                Definition = new NotificationDefinition { Settings = new SlackSettings() }
            };
        }

        [Test]
        public void discord_book_delete_should_show_author_and_title_only()
        {
            DiscordPayload payload = null;
            var subject = CreateDiscord(p => payload = p);

            subject.OnBookDelete(new BookDeleteMessage(CreateBook(), false));

            payload.Embeds[0].Title.Should().Be("Example Author - Example Book");
        }

        [Test]
        public void discord_book_file_delete_should_show_author_and_title_only()
        {
            DiscordPayload payload = null;
            var subject = CreateDiscord(p => payload = p);

            subject.OnBookFileDelete(new BookFileDeleteMessage
            {
                Book = CreateBook(),
                BookFile = new BookFile { Path = "/books/Example Book.epub" }
            });

            payload.Embeds[0].Title.Should().Be("Example Author - Example Book - file deleted");
        }

        [Test]
        public void slack_book_delete_should_show_author_and_title_only()
        {
            SlackPayload payload = null;
            var subject = CreateSlack(p => payload = p);

            subject.OnBookDelete(new BookDeleteMessage(CreateBook(), false));

            payload.Attachments[0].Title.Should().Be("Example Author - Example Book");
        }

        [Test]
        public void slack_book_file_delete_should_show_author_and_title_only()
        {
            SlackPayload payload = null;
            var subject = CreateSlack(p => payload = p);

            subject.OnBookFileDelete(new BookFileDeleteMessage
            {
                Book = CreateBook(),
                BookFile = new BookFile { Path = "/books/Example Book.epub" }
            });

            payload.Attachments[0].Title.Should().Be("Example Author - Example Book - file deleted");
        }
    }
}
