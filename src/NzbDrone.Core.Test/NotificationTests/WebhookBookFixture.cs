using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Notifications.Webhook;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class WebhookBookFixture : TestBase
    {
        [Test]
        public void should_not_set_an_edition_when_none_is_monitored()
        {
            var book = new Book
            {
                Title = "Test Book",
                Editions = new LazyLoaded<List<Edition>>(new List<Edition>
                {
                    new Edition { Title = "Unmonitored", Monitored = false }
                })
            };

            var result = new WebhookBook(book);

            result.Edition.Should().BeNull();
        }

        [Test]
        public void should_set_the_monitored_edition()
        {
            var book = new Book
            {
                Title = "Test Book",
                Editions = new LazyLoaded<List<Edition>>(new List<Edition>
                {
                    new Edition { Title = "Unmonitored", Monitored = false },
                    new Edition { Title = "Monitored", Monitored = true }
                })
            };

            var result = new WebhookBook(book);

            result.Edition.Should().NotBeNull();
            result.Edition.Title.Should().Be("Monitored");
        }
    }
}
