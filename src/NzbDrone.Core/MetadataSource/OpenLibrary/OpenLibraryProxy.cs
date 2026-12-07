using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Books;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource.BookInfo;

namespace NzbDrone.Core.MetadataSource.OpenLibrary
{
    public interface IOpenLibraryProxy
    {
        Author GetAuthor(string foreignAuthorId);
        Tuple<string, Book, List<AuthorMetadata>> GetBook(string foreignBookId);
        List<Book> SearchBooks(string query);
        List<Author> SearchAuthors(string query);
        List<Book> SearchByIsbn(string isbn);
    }

    public class OpenLibraryProxy : IOpenLibraryProxy
    {
        private const string CoverUrl = "https://covers.openlibrary.org/b/id/{0}-L.jpg?default=false";
        private const string AuthorPhotoUrl = "https://covers.openlibrary.org/a/id/{0}-L.jpg?default=false";
        private const int MinRequestIntervalMs = 350;

        private readonly IHttpClient _httpClient;
        private readonly IConfigService _configService;
        private readonly Logger _logger;
        private readonly object _throttleLock = new object();
        private DateTime _lastRequest = DateTime.MinValue;

        public OpenLibraryProxy(IHttpClient httpClient, IConfigService configService, Logger logger)
        {
            _httpClient = httpClient;
            _configService = configService;
            _logger = logger;
        }

        public Author GetAuthor(string foreignAuthorId)
        {
            return GetAuthor(foreignAuthorId, 0);
        }

        private Author GetAuthor(string foreignAuthorId, int depth)
        {
            var authorId = NormalizeId(foreignAuthorId, "openlibrary:author:");
            var author = Get<OlAuthorResponse>($"authors/{authorId}.json");

            if (author?.Location.IsNotNullOrWhiteSpace() == true && depth < 3)
            {
                return GetAuthor(author.Location, depth + 1);
            }

            if (author?.Key.IsNullOrWhiteSpace() != false)
            {
                throw new AuthorNotFoundException(foreignAuthorId);
            }

            var metadata = MapAuthorMetadata(author);
            var works = Get<OlWorksResponse>($"authors/{authorId}/works.json?limit=1000");
            var books = (works?.Entries ?? new List<OlWorkSummary>())
                .Select(x => MapWorkSummary(x, metadata))
                .Where(x => x != null)
                .DistinctBy(x => x.ForeignBookId)
                .ToList();

            return new Author
            {
                Metadata = metadata,
                CleanName = Parser.Parser.CleanAuthorName(metadata.Name),
                Books = books,
                Series = new List<Series>()
            };
        }

        public Tuple<string, Book, List<AuthorMetadata>> GetBook(string foreignBookId)
        {
            return GetBook(foreignBookId, 0);
        }

        private Tuple<string, Book, List<AuthorMetadata>> GetBook(string foreignBookId, int depth)
        {
            var workId = NormalizeId(foreignBookId, "openlibrary:work:");
            var work = Get<OlWorkResponse>($"works/{workId}.json");

            if (work?.Location.IsNotNullOrWhiteSpace() == true && depth < 3)
            {
                return GetBook(work.Location, depth + 1);
            }

            if (work?.Key.IsNullOrWhiteSpace() != false)
            {
                throw new BookNotFoundException(foreignBookId);
            }

            var authorId = work.Authors?.FirstOrDefault()?.Author?.Key;
            AuthorMetadata metadata = null;

            if (authorId.IsNotNullOrWhiteSpace())
            {
                var author = Get<OlAuthorResponse>($"authors/{NormalizeId(authorId, "/authors/")}.json");
                metadata = author == null ? null : MapAuthorMetadata(author);
            }

            metadata ??= new AuthorMetadata
            {
                ForeignAuthorId = "openlibrary:author:unknown",
                Name = "Unknown Author",
                SortName = "unknown author",
                NameLastFirst = "Unknown Author",
                SortNameLastFirst = "unknown author",
                TitleSlug = "unknown"
            };

            var editions = Get<OlEditionsResponse>($"works/{workId}/editions.json?limit=100");
            var book = MapWork(work, metadata, editions);

            return Tuple.Create(metadata.ForeignAuthorId, book, new List<AuthorMetadata> { metadata });
        }

        public List<Book> SearchBooks(string query)
        {
            var response = Get<OlSearchResponse>($"search.json?q={Uri.EscapeDataString(query)}&limit=20&fields=key,title,author_name,author_key,first_publish_year,cover_i,isbn,subject,number_of_pages_median,language");

            return (response?.Docs ?? new List<OlSearchDoc>())
                .Where(x => x.Key.IsNotNullOrWhiteSpace() && x.Title.IsNotNullOrWhiteSpace())
                .Select(MapSearchDoc)
                .Where(x => x != null)
                .ToList();
        }

        public List<Author> SearchAuthors(string query)
        {
            var response = Get<OlAuthorSearchResponse>($"search/authors.json?q={Uri.EscapeDataString(query)}&limit=20");

            return (response?.Docs ?? new List<OlAuthorSearchDoc>())
                .Where(x => x.Key.IsNotNullOrWhiteSpace() && x.Name.IsNotNullOrWhiteSpace())
                .Select(x =>
                {
                    var metadata = new AuthorMetadata
                    {
                        ForeignAuthorId = $"openlibrary:author:{NormalizeId(x.Key, "/authors/")}",
                        TitleSlug = NormalizeId(x.Key, "/authors/"),
                        Name = x.Name,
                        SortName = x.Name.ToLastFirst().ToLowerInvariant(),
                        NameLastFirst = x.Name.ToLastFirst(),
                        SortNameLastFirst = x.Name.ToLastFirst().ToLowerInvariant(),
                        Status = AuthorStatusType.Continuing,
                        Ratings = new Ratings()
                    };

                    metadata.Links.Add(new Links { Url = $"https://openlibrary.org/authors/{NormalizeId(x.Key, "/authors/")}", Name = "Open Library" });

                    return new Author
                    {
                        Metadata = metadata,
                        CleanName = Parser.Parser.CleanAuthorName(x.Name),
                        Books = new List<Book>(),
                        Series = new List<Series>()
                    };
                })
                .ToList();
        }

        public List<Book> SearchByIsbn(string isbn)
        {
            return SearchBooks($"isbn:{isbn}");
        }

        private T Get<T>(string route)
        where T : class
        {
            Throttle();

            var baseUrl = (_configService.OpenLibraryUrl.IsNullOrWhiteSpace()
                ? "https://openlibrary.org"
                : _configService.OpenLibraryUrl).TrimEnd('/');

            var request = new HttpRequestBuilder(baseUrl + "/{route}")
                .SetSegment("route", route)
                .Accept(HttpAccept.Json)
                .SetHeader("User-Agent", "Readarr (OpenLibrary metadata)")
                .Build();

            request.SuppressHttpError = true;

            var response = _httpClient.Get(request);

            if (response.HasHttpError)
            {
                _logger.Warn("OpenLibrary request failed: {0} {1}", response.StatusCode, route);
                throw new BookInfoException($"OpenLibrary request failed with HTTP {(int)response.StatusCode}");
            }

            return STJson.Deserialize(response.Content, typeof(T)) as T;
        }

        private void Throttle()
        {
            lock (_throttleLock)
            {
                var elapsed = (DateTime.UtcNow - _lastRequest).TotalMilliseconds;

                if (elapsed < MinRequestIntervalMs)
                {
                    Thread.Sleep((int)(MinRequestIntervalMs - elapsed));
                }

                _lastRequest = DateTime.UtcNow;
            }
        }

        private static string NormalizeId(string id, string prefix)
        {
            if (id.IsNullOrWhiteSpace())
            {
                return id;
            }

            return id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? id.Substring(prefix.Length)
                : id.TrimStart('/').Split('/').Last();
        }

        private static AuthorMetadata MapAuthorMetadata(OlAuthorResponse author)
        {
            var id = NormalizeId(author.Key, "/authors/");
            var name = author.Name ?? author.PersonalName ?? "Unknown Author";

            var metadata = new AuthorMetadata
            {
                ForeignAuthorId = $"openlibrary:author:{id}",
                TitleSlug = id,
                Name = name,
                SortName = name.ToLastFirst().ToLowerInvariant(),
                NameLastFirst = name.ToLastFirst(),
                SortNameLastFirst = name.ToLastFirst().ToLowerInvariant(),
                Overview = ReadText(author.Bio),
                Status = AuthorStatusType.Continuing,
                Ratings = new Ratings()
            };

            metadata.Links.Add(new Links { Url = $"https://openlibrary.org/authors/{id}", Name = "Open Library" });

            foreach (var photo in author.Photos ?? new List<long>())
            {
                metadata.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Poster, string.Format(AuthorPhotoUrl, photo)));
            }

            return metadata;
        }

        private static Book MapWorkSummary(OlWorkSummary work, AuthorMetadata metadata)
        {
            if (work?.Key.IsNullOrWhiteSpace() != false || work.Title.IsNullOrWhiteSpace())
            {
                return null;
            }

            var id = NormalizeId(work.Key, "/works/");
            var edition = new Edition
            {
                ForeignEditionId = $"openlibrary:work:{id}",
                TitleSlug = id,
                Title = work.Title,
                Monitored = true,
                Ratings = new Ratings()
            };

            foreach (var cover in work.Covers ?? new List<long>())
            {
                edition.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Cover, string.Format(CoverUrl, cover)));
                break;
            }

            edition.Links.Add(new Links { Url = $"https://openlibrary.org/works/{id}", Name = "Open Library" });

            var book = new Book
            {
                ForeignBookId = $"openlibrary:work:{id}",
                TitleSlug = id,
                Title = work.Title,
                CleanTitle = Parser.Parser.CleanAuthorName(work.Title),
                ReleaseDate = ParseDate(work.FirstPublishDate),
                Genres = (work.Subjects ?? new List<string>()).Take(10).ToList(),
                AnyEditionOk = true,
                AuthorMetadata = metadata,
                Author = new Author
                {
                    Metadata = metadata,
                    CleanName = Parser.Parser.CleanAuthorName(metadata.Name)
                }
            };

            book.Editions = new List<Edition> { edition };
            book.Links.Add(new Links { Url = $"https://openlibrary.org/works/{id}", Name = "Open Library" });

            return book;
        }

        private static Book MapWork(OlWorkResponse work, AuthorMetadata metadata, OlEditionsResponse editions)
        {
            var id = NormalizeId(work.Key, "/works/");
            var book = new Book
            {
                ForeignBookId = $"openlibrary:work:{id}",
                TitleSlug = id,
                Title = work.Title,
                CleanTitle = Parser.Parser.CleanAuthorName(work.Title),
                ReleaseDate = ParseDate(work.FirstPublishDate),
                Genres = (work.Subjects ?? new List<string>()).Take(10).ToList(),
                AnyEditionOk = true,
                AuthorMetadata = metadata,
                Author = new Author
                {
                    Metadata = metadata,
                    CleanName = Parser.Parser.CleanAuthorName(metadata.Name)
                }
            };

            var mappedEditions = (editions?.Entries ?? new List<OlEdition>())
                .Select(x => MapEdition(x, id))
                .Where(x => x != null)
                .ToList();

            if (mappedEditions.Count == 0)
            {
                mappedEditions.Add(MapWorkSummary(new OlWorkSummary
                {
                    Key = work.Key,
                    Title = work.Title,
                    FirstPublishDate = work.FirstPublishDate,
                    Covers = work.Covers,
                    Subjects = work.Subjects
                }, metadata).Editions.Value.First());
            }

            book.Editions = mappedEditions;
            book.Links.Add(new Links { Url = $"https://openlibrary.org/works/{id}", Name = "Open Library" });

            return book;
        }

        private static Edition MapEdition(OlEdition edition, string workId)
        {
            if (edition?.Key.IsNullOrWhiteSpace() != false)
            {
                return null;
            }

            var id = NormalizeId(edition.Key, "/books/");
            var mapped = new Edition
            {
                ForeignEditionId = $"openlibrary:edition:{id}",
                TitleSlug = id,
                Title = edition.Title ?? "Unknown Edition",
                Isbn13 = edition.Isbn13?.FirstOrDefault() ?? edition.Isbn10?.FirstOrDefault(),
                Publisher = edition.Publishers?.FirstOrDefault(),
                PageCount = edition.NumberOfPages ?? 0,
                Language = edition.Languages?.FirstOrDefault()?.Key?.Split('/').Last(),
                Monitored = true,
                Ratings = new Ratings()
            };

            foreach (var cover in edition.Covers ?? new List<long>())
            {
                mapped.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Cover, string.Format(CoverUrl, cover)));
                break;
            }

            mapped.Links.Add(new Links { Url = $"https://openlibrary.org/books/{id}", Name = "Open Library" });

            return mapped;
        }

        private static Book MapSearchDoc(OlSearchDoc doc)
        {
            var id = NormalizeId(doc.Key, "/works/");
            var name = doc.AuthorName?.FirstOrDefault() ?? "Unknown Author";

            var metadata = new AuthorMetadata
            {
                ForeignAuthorId = doc.AuthorKey?.FirstOrDefault() == null
                    ? "openlibrary:author:unknown"
                    : $"openlibrary:author:{NormalizeId(doc.AuthorKey[0], "/authors/")}",
                TitleSlug = doc.AuthorKey?.FirstOrDefault() == null ? "unknown" : NormalizeId(doc.AuthorKey[0], "/authors/"),
                Name = name,
                SortName = name.ToLastFirst().ToLowerInvariant(),
                NameLastFirst = name.ToLastFirst(),
                SortNameLastFirst = name.ToLastFirst().ToLowerInvariant(),
                Status = AuthorStatusType.Continuing,
                Ratings = new Ratings()
            };

            var edition = new Edition
            {
                ForeignEditionId = $"openlibrary:work:{id}",
                TitleSlug = id,
                Title = doc.Title,
                Isbn13 = doc.Isbn?.FirstOrDefault(),
                PageCount = doc.NumberOfPagesMedian ?? 0,
                Language = doc.Language?.FirstOrDefault(),
                Monitored = true,
                Ratings = new Ratings()
            };

            if (doc.CoverId.HasValue)
            {
                edition.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Cover, string.Format(CoverUrl, doc.CoverId.Value)));
            }

            edition.Links.Add(new Links { Url = $"https://openlibrary.org/works/{id}", Name = "Open Library" });

            var book = new Book
            {
                ForeignBookId = $"openlibrary:work:{id}",
                TitleSlug = id,
                Title = doc.Title,
                CleanTitle = Parser.Parser.CleanAuthorName(doc.Title),
                ReleaseDate = doc.FirstPublishYear.HasValue ? new DateTime(doc.FirstPublishYear.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc) : null,
                Genres = (doc.Subject ?? new List<string>()).Take(10).ToList(),
                AnyEditionOk = true,
                AuthorMetadata = metadata,
                Author = new Author
                {
                    Metadata = metadata,
                    CleanName = Parser.Parser.CleanAuthorName(name)
                }
            };

            book.Editions = new List<Edition> { edition };
            book.Links.Add(new Links { Url = $"https://openlibrary.org/works/{id}", Name = "Open Library" });

            return book;
        }

        private static DateTime? ParseDate(string value)
        {
            if (value.IsNullOrWhiteSpace())
            {
                return null;
            }

            if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
            {
                return date;
            }

            var year = new string(value.TakeWhile(char.IsDigit).ToArray());

            return int.TryParse(year, out var parsedYear)
                ? new DateTime(parsedYear, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                : null;
        }

        private static string ReadText(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Object when element.TryGetProperty("value", out var value) => value.GetString(),
                _ => null
            };
        }

        private class OlSearchResponse
        {
            [JsonPropertyName("docs")]
            public List<OlSearchDoc> Docs { get; set; } = new List<OlSearchDoc>();
        }

        private class OlSearchDoc
        {
            [JsonPropertyName("key")]
            public string Key { get; set; }

            [JsonPropertyName("title")]
            public string Title { get; set; }

            [JsonPropertyName("author_name")]
            public List<string> AuthorName { get; set; }

            [JsonPropertyName("author_key")]
            public List<string> AuthorKey { get; set; }

            [JsonPropertyName("first_publish_year")]
            public int? FirstPublishYear { get; set; }

            [JsonPropertyName("cover_i")]
            public long? CoverId { get; set; }

            [JsonPropertyName("isbn")]
            public List<string> Isbn { get; set; }

            [JsonPropertyName("subject")]
            public List<string> Subject { get; set; }

            [JsonPropertyName("number_of_pages_median")]
            public int? NumberOfPagesMedian { get; set; }

            [JsonPropertyName("language")]
            public List<string> Language { get; set; }
        }

        private class OlAuthorSearchResponse
        {
            [JsonPropertyName("docs")]
            public List<OlAuthorSearchDoc> Docs { get; set; } = new List<OlAuthorSearchDoc>();
    }

        private class OlAuthorSearchDoc
        {
            [JsonPropertyName("key")]
            public string Key { get; set; }

            [JsonPropertyName("name")]
            public string Name { get; set; }
        }

        private class OlAuthorResponse
        {
            [JsonPropertyName("key")]
            public string Key { get; set; }

            [JsonPropertyName("location")]
            public string Location { get; set; }

            [JsonPropertyName("name")]
            public string Name { get; set; }

            [JsonPropertyName("personal_name")]
            public string PersonalName { get; set; }

            [JsonPropertyName("bio")]
            public JsonElement Bio { get; set; }

            [JsonPropertyName("photos")]
            public List<long> Photos { get; set; }
        }

        private class OlWorksResponse
        {
            [JsonPropertyName("entries")]
            public List<OlWorkSummary> Entries { get; set; } = new List<OlWorkSummary>();
        }

        private class OlWorkSummary
        {
            [JsonPropertyName("key")]
            public string Key { get; set; }

            [JsonPropertyName("title")]
            public string Title { get; set; }

            [JsonPropertyName("first_publish_date")]
            public string FirstPublishDate { get; set; }

            [JsonPropertyName("covers")]
            public List<long> Covers { get; set; }

            [JsonPropertyName("subjects")]
            public List<string> Subjects { get; set; }
        }

        private class OlWorkResponse
        {
            [JsonPropertyName("key")]
            public string Key { get; set; }

            [JsonPropertyName("location")]
            public string Location { get; set; }

            [JsonPropertyName("title")]
            public string Title { get; set; }

            [JsonPropertyName("first_publish_date")]
            public string FirstPublishDate { get; set; }

            [JsonPropertyName("covers")]
            public List<long> Covers { get; set; }

            [JsonPropertyName("subjects")]
            public List<string> Subjects { get; set; }

            [JsonPropertyName("authors")]
            public List<OlWorkAuthor> Authors { get; set; }
        }

        private class OlWorkAuthor
        {
            [JsonPropertyName("author")]
            public OlAuthorKey Author { get; set; }
        }

        private class OlAuthorKey
        {
            [JsonPropertyName("key")]
            public string Key { get; set; }
        }

        private class OlEditionsResponse
        {
            [JsonPropertyName("entries")]
            public List<OlEdition> Entries { get; set; } = new List<OlEdition>();
        }

        private class OlEdition
        {
            [JsonPropertyName("key")]
            public string Key { get; set; }

            [JsonPropertyName("title")]
            public string Title { get; set; }

            [JsonPropertyName("publishers")]
            public List<string> Publishers { get; set; }

            [JsonPropertyName("number_of_pages")]
            public int? NumberOfPages { get; set; }

            [JsonPropertyName("isbn_10")]
            public List<string> Isbn10 { get; set; }

            [JsonPropertyName("isbn_13")]
            public List<string> Isbn13 { get; set; }

            [JsonPropertyName("languages")]
            public List<OlLanguage> Languages { get; set; }

            [JsonPropertyName("covers")]
            public List<long> Covers { get; set; }
        }

        private class OlLanguage
        {
            [JsonPropertyName("key")]
            public string Key { get; set; }
        }
    }
}
