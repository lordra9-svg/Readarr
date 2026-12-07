using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Books;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications.Discord.Payloads;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.Discord
{
    public class Discord : NotificationBase<DiscordSettings>
    {
        private readonly IDiscordProxy _proxy;

        public Discord(IDiscordProxy proxy)
        {
            _proxy = proxy;
        }

        public override string Name => "Discord";
        public override string Link => "https://support.discordapp.com/hc/en-us/articles/228383668-Intro-to-Webhooks";

        public override void OnGrab(GrabMessage message)
        {
            var books = message.RemoteBook?.Books ?? new List<Book>();
            var book = books.FirstOrDefault();
            var edition = GetEdition(book);
            var embed = CreateEmbed("Book Grabbed", message.Author, books, DiscordColors.Warning);

            if (Settings.GrabFields != null)
            {
                AddCoverAndPoster(embed, Settings.GrabFields, edition, message.Author?.Metadata?.Value);

                foreach (var field in Settings.GrabFields)
                {
                    var discordField = new DiscordField();

                    switch ((DiscordGrabFieldType)field)
                    {
                        case DiscordGrabFieldType.Overview:
                            discordField.Name = "Overview";
                            discordField.Value = Truncate(edition?.Overview);
                            break;
                        case DiscordGrabFieldType.Rating:
                            discordField.Name = "Rating";
                            discordField.Value = book?.Ratings?.Value.ToString();
                            break;
                        case DiscordGrabFieldType.Genres:
                            discordField.Name = "Genres";
                            discordField.Value = book?.Genres == null ? null : string.Join(", ", book.Genres.Take(5));
                            break;
                        case DiscordGrabFieldType.Quality:
                            discordField.Name = "Quality";
                            discordField.Inline = true;
                            discordField.Value = message.Quality?.Quality?.Name;
                            break;
                        case DiscordGrabFieldType.Group:
                            discordField.Name = "Group";
                            discordField.Value = message.RemoteBook?.ParsedBookInfo?.ReleaseGroup;
                            break;
                        case DiscordGrabFieldType.Size:
                            discordField.Name = "Size";
                            discordField.Value = FormatSize(message.RemoteBook?.Release?.Size ?? 0);
                            discordField.Inline = true;
                            break;
                        case DiscordGrabFieldType.Release:
                            discordField.Name = "Release";
                            discordField.Value = message.RemoteBook?.Release?.Title.IsNullOrWhiteSpace() == true
                                ? null
                                : $"```{message.RemoteBook.Release.Title}```";
                            break;
                        case DiscordGrabFieldType.Links:
                            discordField.Name = "Links";
                            discordField.Value = GetLinksString(edition);
                            break;
                        case DiscordGrabFieldType.CustomFormats:
                            discordField.Name = "Custom Formats";
                            discordField.Value = message.RemoteBook?.CustomFormats == null
                                ? null
                                : Limit(string.Join("|", message.RemoteBook.CustomFormats.Select(x => x.Name)), 1024);
                            break;
                        case DiscordGrabFieldType.CustomFormatScore:
                            discordField.Name = "Custom Format Score";
                            discordField.Value = message.RemoteBook?.CustomFormatScore.ToString();
                            break;
                        case DiscordGrabFieldType.Indexer:
                            discordField.Name = "Indexer";
                            discordField.Value = message.RemoteBook?.Release?.Indexer;
                            break;
                    }

                    AddField(embed, discordField);
                }
            }

            var payload = CreatePayload(null, new List<Embed> { embed });

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnReleaseImport(BookDownloadMessage message)
        {
            var bookFiles = message.BookFiles ?? new List<BookFile>();
            var bookFile = bookFiles.FirstOrDefault();
            var edition = bookFile?.Edition?.Value;
            var isUpgrade = message.OldFiles?.Count > 0;
            var embed = CreateEmbed(isUpgrade ? "Book Upgraded" : "Book Imported",
                                    message.Author,
                                    new List<Book> { message.Book },
                                    isUpgrade ? DiscordColors.Upgrade : DiscordColors.Success);

            if (Settings.ImportFields != null)
            {
                AddCoverAndPoster(embed, Settings.ImportFields, edition, message.Author?.Metadata?.Value);

                foreach (var field in Settings.ImportFields)
                {
                    var discordField = new DiscordField();

                    switch ((DiscordImportFieldType)field)
                    {
                        case DiscordImportFieldType.Overview:
                            discordField.Name = "Overview";
                            discordField.Value = Truncate(edition?.Overview);
                            break;
                        case DiscordImportFieldType.Rating:
                            discordField.Name = "Rating";
                            discordField.Value = message.Book?.Ratings?.Value.ToString();
                            break;
                        case DiscordImportFieldType.Genres:
                            discordField.Name = "Genres";
                            discordField.Value = message.Book?.Genres == null ? null : string.Join(", ", message.Book.Genres.Take(5));
                            break;
                        case DiscordImportFieldType.Quality:
                            discordField.Name = "Quality";
                            discordField.Inline = true;
                            discordField.Value = bookFile?.Quality?.Quality?.Name;
                            break;
                        case DiscordImportFieldType.Group:
                            discordField.Name = "Group";
                            discordField.Value = bookFile?.ReleaseGroup;
                            break;
                        case DiscordImportFieldType.Size:
                            discordField.Name = "Size";
                            discordField.Value = FormatSize(bookFiles.Sum(x => x.Size));
                            discordField.Inline = true;
                            break;
                        case DiscordImportFieldType.Release:
                            discordField.Name = "Release";
                            discordField.Value = bookFile?.SceneName;
                            break;
                        case DiscordImportFieldType.Links:
                            discordField.Name = "Links";
                            discordField.Value = GetLinksString(edition);
                            break;
                    }

                    AddField(embed, discordField);
                }
            }

            var payload = CreatePayload(null, new List<Embed> { embed });

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnRename(Author author, List<RenamedBookFile> renamedFiles)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Title = author.Name,
                }
            };

            var payload = CreatePayload("Renamed", attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnAuthorAdded(Author author)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Title = author.Name,
                    Fields = new List<DiscordField>()
                    {
                        new ()
                        {
                            Name = "Links",
                            Value = string.Join(" / ", author.Metadata.Value.Links.Select(link => $"[{link.Name}]({link.Url})"))
                        }
                    },
                }
            };
            var payload = CreatePayload("Author Added", attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnAuthorDelete(AuthorDeleteMessage deleteMessage)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Title = deleteMessage.Author.Name,
                    Description = deleteMessage.DeletedFilesMessage
                }
            };

            var payload = CreatePayload("Author Deleted", attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnBookDelete(BookDeleteMessage deleteMessage)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Title = $"{deleteMessage.Book.Author.Value.Name} - ${deleteMessage.Book.Title}",
                    Description = deleteMessage.DeletedFilesMessage
                }
            };

            var payload = CreatePayload("Book Deleted", attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnBookFileDelete(BookFileDeleteMessage deleteMessage)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Title = $"{deleteMessage.Book.Author.Value.Name} - ${deleteMessage.Book.Title} - file deleted",
                    Description = deleteMessage.BookFile.Path
                }
            };

            var payload = CreatePayload("Book File Deleted", attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Title = healthCheck.Source.Name,
                    Text = healthCheck.Message,
                    Color = healthCheck.Type == HealthCheck.HealthCheckResult.Warning ? (int)DiscordColors.Warning : (int)DiscordColors.Danger
                }
            };

            var payload = CreatePayload("Health Issue", attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnBookRetag(BookRetagMessage message)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Title = BOOK_RETAGGED_TITLE,
                    Text = message.Message
                }
            };

            var payload = CreatePayload($"Track file tags updated: {message.Message}", attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnDownloadFailure(DownloadFailedMessage message)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Description = message.Message,
                    Title = message.SourceTitle,
                    Text = message.Message,
                    Color = (int)DiscordColors.Danger
                }
            };
            var payload = CreatePayload($"Download Failed: {message.Message}", attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnImportFailure(BookDownloadMessage message)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Description = message.Message,
                    Title = message.Book?.Title ?? message.Message,
                    Text = message.Message,
                    Color = (int)DiscordColors.Warning
                }
            };
            var payload = CreatePayload($"Import Failed: {message.Message}", attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
            var attachments = new List<Embed>
            {
                new ()
                {
                    Author = new DiscordAuthor
                    {
                        Name = Settings.Author.IsNullOrWhiteSpace() ? Environment.MachineName : Settings.Author,
                        IconUrl = "https://raw.githubusercontent.com/Readarr/Readarr/develop/Logo/256.png"
                    },
                    Title = APPLICATION_UPDATE_TITLE,
                    Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                    Color = (int)DiscordColors.Standard,
                    Fields = new List<DiscordField>()
                    {
                        new ()
                        {
                            Name = "Previous Version",
                            Value = updateMessage.PreviousVersion.ToString()
                        },
                        new ()
                        {
                            Name = "New Version",
                            Value = updateMessage.NewVersion.ToString()
                        }
                    },
                }
            };

            var payload = CreatePayload(null, attachments);

            _proxy.SendPayload(payload, Settings);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            failures.AddIfNotNull(TestMessage());

            return new ValidationResult(failures);
        }

        public ValidationFailure TestMessage()
        {
            try
            {
                var message = $"Test message from Readarr posted at {DateTime.Now}";
                var payload = CreatePayload(message);

                _proxy.SendPayload(payload, Settings);
            }
            catch (DiscordException ex)
            {
                return new NzbDroneValidationFailure("Unable to post", ex.Message);
            }

            return null;
        }

        private static Edition GetEdition(Book book)
        {
            var editions = book?.Editions?.Value;

            return editions?.FirstOrDefault(x => x.Monitored) ?? editions?.FirstOrDefault();
        }

        private Embed CreateEmbed(string description, Author author, IEnumerable<Book> books, DiscordColors color)
        {
            return new Embed
            {
                Author = new DiscordAuthor
                {
                    Name = Settings.Author.IsNullOrWhiteSpace() ? Environment.MachineName : Settings.Author,
                    IconUrl = "https://raw.githubusercontent.com/readarr/Readarr/develop/Logo/256.png"
                },
                Url = author?.ForeignAuthorId.IsNullOrWhiteSpace() == false
                    ? $"https://www.goodreads.com/author/show/{author.ForeignAuthorId}"
                    : null,
                Description = description,
                Title = GetTitle(author, books),
                Color = (int)color,
                Fields = new List<DiscordField>(),
                Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
            };
        }

        private static void AddCoverAndPoster(Embed embed, IEnumerable<int> fields, Edition edition, AuthorMetadata authorMetadata)
        {
            var selected = fields.ToList();

            if (selected.Contains((int)DiscordGrabFieldType.Cover))
            {
                var coverUrl = edition?.Images?.FirstOrDefault(x => x.CoverType == MediaCoverTypes.Cover)?.Url;

                if (coverUrl.IsNotNullOrWhiteSpace())
                {
                    embed.Image = new DiscordImage { Url = coverUrl };
                }
            }

            if (selected.Contains((int)DiscordGrabFieldType.Poster))
            {
                var posterUrl = authorMetadata?.Images?.FirstOrDefault(x => x.CoverType == MediaCoverTypes.Poster)?.Url;

                if (posterUrl.IsNotNullOrWhiteSpace())
                {
                    embed.Thumbnail = new DiscordImage { Url = posterUrl };
                }
            }
        }

        private static void AddField(Embed embed, DiscordField field)
        {
            if (field.Name.IsNotNullOrWhiteSpace() && field.Value.IsNotNullOrWhiteSpace())
            {
                embed.Fields.Add(field);
            }
        }

        private static string Limit(string value, int maxLength)
        {
            if (value.IsNullOrWhiteSpace() || value.Length <= maxLength)
            {
                return value;
            }

            return value.Substring(0, maxLength - 3) + "...";
        }

        private static string GetTitle(Author author, IEnumerable<Book> books)
        {
            var titles = books?
                .Select(x => x?.Title)
                .Where(x => x.IsNotNullOrWhiteSpace())
                .ToList();

            if (titles == null || titles.Count == 0)
            {
                return author?.Name;
            }

            return Limit($"{author?.Name} - {string.Join(" + ", titles)}", 256);
        }

        private static string GetLinksString(Edition edition)
        {
            var links = edition?.Links?
                .Select(link => $"[{link.Name}]({link.Url})")
                .ToList();

            return links == null || links.Count == 0 ? null : string.Join(" / ", links);
        }

        private static string Truncate(string value)
        {
            if (value.IsNullOrWhiteSpace())
            {
                return value;
            }

            return value.Length <= 300 ? value : value.Substring(0, 300) + "...";
        }

        private static string FormatSize(long byteCount)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB", "PB", "EB" };

            if (byteCount == 0)
            {
                return "0 B";
            }

            var bytes = Math.Abs(byteCount);
            var place = Convert.ToInt32(Math.Floor(Math.Log(bytes, 1024)));
            var number = Math.Round(bytes / Math.Pow(1024, place), 1);

            return $"{Math.Sign(byteCount) * number} {suffixes[place]}";
        }

        private DiscordPayload CreatePayload(string message, List<Embed> embeds = null)
        {
            var avatar = Settings.Avatar;

            var payload = new DiscordPayload
            {
                Username = Settings.Username,
                Content = message,
                Embeds = embeds
            };

            if (avatar.IsNotNullOrWhiteSpace())
            {
                payload.AvatarUrl = avatar;
            }

            if (Settings.Username.IsNotNullOrWhiteSpace())
            {
                payload.Username = Settings.Username;
            }

            return payload;
        }
    }
}
