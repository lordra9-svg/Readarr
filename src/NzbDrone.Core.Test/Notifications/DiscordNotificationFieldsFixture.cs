using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Discord;
using NzbDrone.Core.Notifications.Discord.Payloads;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Notifications
{
    [TestFixture]
    public class DiscordNotificationFieldsFixture : CoreTest
    {
        private DiscordPayload _payload;
        private Discord _subject;

        private static Author CreateAuthor()
        {
            return new Author
            {
                Metadata = new AuthorMetadata
                {
                    Name = "Example Author",
                    ForeignAuthorId = "123",
                    Images = new List<MediaCover.MediaCover>
                    {
                        new MediaCover.MediaCover(MediaCoverTypes.Poster, "https://example.com/poster.jpg")
                    }
                }
            };
        }

        private static Edition CreateEdition()
        {
            return new Edition
            {
                Monitored = true,
                Overview = "An overview",
                Images = new List<MediaCover.MediaCover>
                {
                    new MediaCover.MediaCover(MediaCoverTypes.Cover, "https://example.com/cover.jpg")
                },
                Links = new List<Links>
                {
                    new Links { Name = "Goodreads", Url = "https://example.com/book" }
                }
            };
        }

        private static Book CreateBook(Edition edition)
        {
            return new Book
            {
                Title = "Example Book",
                Genres = new List<string> { "Fantasy", "Science Fiction" },
                Editions = new List<Edition> { edition }
            };
        }

        private GrabMessage CreateGrabMessage(Author author, Book book)
        {
            var remoteBook = new RemoteBook
            {
                Author = author,
                Release = new ReleaseInfo { Title = "Example.Release", Size = 1024 * 1024, Indexer = "Example Indexer" },
                ParsedBookInfo = new ParsedBookInfo { ReleaseGroup = "EXAMPLE" },
                CustomFormats = new List<CustomFormat> { new CustomFormat("Example CF") },
                CustomFormatScore = 17
            };

            remoteBook.Books.Add(book);

            return new GrabMessage
            {
                Author = author,
                RemoteBook = remoteBook,
                Quality = new QualityModel(Quality.MP3)
            };
        }

        [SetUp]
        public void Setup()
        {
            var proxy = new Mock<IDiscordProxy>();
            proxy.Setup(p => p.SendPayload(It.IsAny<DiscordPayload>(), It.IsAny<DiscordSettings>()))
                 .Callback<DiscordPayload, DiscordSettings>((payload, _) => _payload = payload);

            _subject = new Discord(proxy.Object)
            {
                Definition = new NotificationDefinition { Settings = new DiscordSettings() }
            };
        }

        [Test]
        public void grab_should_only_include_selected_fields()
        {
            var author = CreateAuthor();
            var book = CreateBook(CreateEdition());
            _subject.Definition.Settings = new DiscordSettings { GrabFields = new[] { 3, 5 } };

            _subject.OnGrab(CreateGrabMessage(author, book));

            var embed = _payload.Embeds.Single();
            embed.Description.Should().Be("Book Grabbed");
            embed.Title.Should().Be("Example Author - Example Book");
            embed.Fields.Select(f => f.Name).Should().Equal("Quality", "Size");
            embed.Fields.Single(f => f.Name == "Quality").Value.Should().Be("MP3");
            embed.Fields.Single(f => f.Name == "Size").Value.Should().Be("1 MB");
            embed.Image.Should().BeNull();
            embed.Thumbnail.Should().BeNull();
        }

        [Test]
        public void grab_should_include_cover_and_poster_when_selected()
        {
            var author = CreateAuthor();
            var book = CreateBook(CreateEdition());
            _subject.Definition.Settings = new DiscordSettings { GrabFields = new[] { 8, 9 } };

            _subject.OnGrab(CreateGrabMessage(author, book));

            var embed = _payload.Embeds.Single();
            embed.Image.Url.Should().Be("https://example.com/cover.jpg");
            embed.Thumbnail.Url.Should().Be("https://example.com/poster.jpg");
        }

        [Test]
        public void import_should_describe_an_upgrade_and_include_selected_fields()
        {
            var author = CreateAuthor();
            var edition = CreateEdition();
            var book = CreateBook(edition);
            _subject.Definition.Settings = new DiscordSettings { ImportFields = new[] { 3, 4, 5 } };

            _subject.OnReleaseImport(new BookDownloadMessage
            {
                Author = author,
                Book = book,
                BookFiles = new List<BookFile>
                {
                    new BookFile
                    {
                        Edition = edition,
                        Quality = new QualityModel(Quality.M4B),
                        ReleaseGroup = "EXAMPLE",
                        SceneName = "Example.Scene",
                        Size = 1024
                    }
                },
                OldFiles = new List<BookFile> { new BookFile() }
            });

            var embed = _payload.Embeds.Single();
            embed.Description.Should().Be("Book Upgraded");
            embed.Fields.Select(f => f.Name).Should().Equal("Quality", "Group", "Size");
            embed.Fields.Single(f => f.Name == "Quality").Value.Should().Be("M4B");
            embed.Fields.Single(f => f.Name == "Group").Value.Should().Be("EXAMPLE");
            embed.Fields.Single(f => f.Name == "Size").Value.Should().Be("1 KB");
        }
    }
}
