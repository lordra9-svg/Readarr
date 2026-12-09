using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AuthorStats;
using NzbDrone.Core.Books;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Http.REST.Attributes;
using NzbDrone.SignalR;
using Readarr.Http;

namespace Readarr.Api.V1.Books
{
    [V1ApiController]
    public class BookController : BookControllerWithSignalR,
        IHandle<BookGrabbedEvent>,
        IHandle<BookEditedEvent>,
        IHandle<BookUpdatedEvent>,
        IHandle<BookDeletedEvent>,
        IHandle<BookImportedEvent>,
        IHandle<TrackImportedEvent>,
        IHandle<BookFileDeletedEvent>
    {
        protected readonly IAuthorService _authorService;
        protected readonly IEditionService _editionService;
        protected readonly IAddBookService _addBookService;
        protected readonly IMediaFileService _mediaFileService;

        public BookController(IAuthorService authorService,
                          IBookService bookService,
                          IAddBookService addBookService,
                          IEditionService editionService,
                          IMediaFileService mediaFileService,
                          ISeriesBookLinkService seriesBookLinkService,
                          IAuthorStatisticsService authorStatisticsService,
                          IMapCoversToLocal coverMapper,
                          IUpgradableSpecification upgradableSpecification,
                          IBroadcastSignalRMessage signalRBroadcaster,
                          QualityProfileExistsValidator qualityProfileExistsValidator,
                          MetadataProfileExistsValidator metadataProfileExistsValidator)

        : base(bookService, seriesBookLinkService, authorStatisticsService, coverMapper, upgradableSpecification, signalRBroadcaster)
        {
            _authorService = authorService;
            _editionService = editionService;
            _addBookService = addBookService;
            _mediaFileService = mediaFileService;

            PostValidator.RuleFor(s => s.ForeignBookId).NotEmpty();
            PostValidator.RuleFor(s => s.Author.QualityProfileId).SetValidator(qualityProfileExistsValidator).When(s => s.Author != null);
            PostValidator.RuleFor(s => s.Author.MetadataProfileId).SetValidator(metadataProfileExistsValidator).When(s => s.Author != null);
            PostValidator.RuleFor(s => s.Author.RootFolderPath).IsValidPath().When(s => s.Author != null && s.Author.Path.IsNullOrWhiteSpace());
            PostValidator.RuleFor(s => s.Author.ForeignAuthorId).NotEmpty().When(s => s.Author != null);
            PostValidator.RuleFor(s => s.AuthorId)
                         .Must(authorId => TryGetAuthorById(authorId) != null)
                         .WithMessage("Author with the given authorId does not exist")
                         .When(s => s.Author == null && s.AuthorId > 0);
        }

        [HttpGet]
        public object GetBooks([FromQuery] int? authorId,
            [FromQuery] List<int> bookIds,
            [FromQuery] string titleSlug,
            [FromQuery] bool includeAllAuthorBooks = false,
            [FromQuery] PagingRequestResource paging = null)
        {
            if (authorId.HasValue || bookIds.Any() || titleSlug.IsNotNullOrWhiteSpace())
            {
                return GetBooksWithSpecificParameters(authorId, bookIds, titleSlug, includeAllAuthorBooks);
            }

            if (paging != null &&
                (paging.Page.HasValue ||
                 paging.PageSize.HasValue ||
                 paging.SortKey.IsNotNullOrWhiteSpace() ||
                 paging.SortDirection.HasValue))
            {
                return GetBooksWithPagination(paging);
            }

            return GetBooksFallback();
        }

        private List<BookResource> GetBooksWithSpecificParameters(int? authorId, List<int> bookIds, string titleSlug, bool includeAllAuthorBooks)
        {
            if (authorId.HasValue)
            {
                var books = _bookService.GetBooksByAuthor(authorId.Value);

                var author = _authorService.GetAuthor(authorId.Value);
                var editions = _editionService.GetEditionsByAuthor(authorId.Value)
                    .GroupBy(x => x.BookId)
                    .ToDictionary(x => x.Key, y => y.ToList());

                foreach (var book in books)
                {
                    book.Author = author;
                    if (editions.TryGetValue(book.Id, out var bookEditions))
                    {
                        book.Editions = bookEditions;
                    }
                    else
                    {
                        book.Editions = new List<Edition>();
                    }
                }

                return MapToResource(books, false);
            }

            if (titleSlug.IsNotNullOrWhiteSpace())
            {
                var book = _bookService.FindBySlug(titleSlug);

                if (book == null)
                {
                    return MapToResource(new List<Book>(), false);
                }

                if (includeAllAuthorBooks)
                {
                    return MapToResource(_bookService.GetBooksByAuthor(book.AuthorId), false);
                }
                else
                {
                    return MapToResource(new List<Book> { book }, false);
                }
            }

            return MapToResource(_bookService.GetBooks(bookIds), false);
        }

        private List<BookResource> GetBooksFallback()
        {
            var editionTask = Task.Run(() => _editionService.GetAllMonitoredEditions());
            var metadataTask = Task.Run(() => _authorService.GetAllAuthors());
            var books = _bookService.GetAllBooks();

            var editions = editionTask.GetAwaiter().GetResult().GroupBy(x => x.BookId).ToDictionary(x => x.Key, y => y.ToList());
            var authors = metadataTask.GetAwaiter().GetResult().ToDictionary(x => x.AuthorMetadataId);

            foreach (var book in books)
            {
                book.Author = authors[book.AuthorMetadataId];
                if (editions.TryGetValue(book.Id, out var bookEditions))
                {
                    book.Editions = bookEditions;
                }
                else
                {
                    book.Editions = new List<Edition>();
                }
            }

            return MapToResource(books, false);
        }

        private PagingResource<BookResource> GetBooksWithPagination(PagingRequestResource paging)
        {
            var pagingResource = new PagingResource<BookResource>(paging);
            var pagingSpec = pagingResource.MapToPagingSpec<BookResource, Book>();
            var page = _bookService.GetPaged(pagingSpec);

            return new PagingResource<BookResource>
            {
                Page = page.Page,
                PageSize = page.PageSize,
                SortKey = page.SortKey,
                SortDirection = page.SortDirection,
                TotalRecords = page.TotalRecords,
                Records = MapToResource(page.Records, false)
            };
        }

        [HttpGet("{id:int}/overview")]
        public object Overview(int id)
        {
            var overview = _editionService.GetEditionsByBook(id).FirstOrDefault(x => x.Monitored)?.Overview;
            return new
            {
                id,
                overview
            };
        }

        [RestPostById]
        public ActionResult<BookResource> AddBook(BookResource bookResource)
        {
            PopulateAuthorFromAuthorId(bookResource);

            var book = _addBookService.AddBook(bookResource.ToModel());

            return Created(book.Id);
        }

        [RestPutById]
        public ActionResult<BookResource> UpdateBook(BookResource bookResource)
        {
            var book = _bookService.GetBook(bookResource.Id);

            var model = bookResource.ToModel(book);

            _bookService.UpdateBook(model);
            _editionService.UpdateMany(model.Editions.Value);

            // When the monitored edition changes, move the book's files to it so
            // imports and statistics stay attached to the selected edition.
            var newEdition = model.Editions.Value.SingleOrDefault(e => e.Monitored);

            if (newEdition != null)
            {
                var files = _mediaFileService.GetFilesByBook(model.Id);

                foreach (var file in files)
                {
                    file.EditionId = newEdition.Id;
                    file.Edition = new LazyLoaded<Edition>(newEdition);

                    _mediaFileService.Update(file);
                }
            }

            BroadcastResourceChange(ModelAction.Updated, model.Id);

            return Accepted(model.Id);
        }

        [RestDeleteById]
        public void DeleteBook(int id, bool deleteFiles = false, bool addImportListExclusion = false)
        {
            _bookService.DeleteBook(id, deleteFiles, addImportListExclusion);
        }

        [HttpPut("monitor")]
        public IActionResult SetBooksMonitored([FromBody]BooksMonitoredResource resource)
        {
            _bookService.SetMonitored(resource.BookIds, resource.Monitored);

            if (resource.BookIds.Count == 1)
            {
                _bookService.SetBookMonitored(resource.BookIds.First(), resource.Monitored);
            }
            else
            {
                _bookService.SetMonitored(resource.BookIds, resource.Monitored);
            }

            return Accepted(MapToResource(_bookService.GetBooks(resource.BookIds), false));
        }

        [NonAction]
        public void Handle(BookGrabbedEvent message)
        {
            foreach (var book in message.Book.Books)
            {
                var resource = book.ToResource();
                resource.Grabbed = true;

                BroadcastResourceChange(ModelAction.Updated, resource);
            }
        }

        [NonAction]
        public void Handle(BookEditedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.Book, true));
        }

        [NonAction]
        public void Handle(BookUpdatedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.Book, true));
        }

        [NonAction]
        public void Handle(BookDeletedEvent message)
        {
            BroadcastResourceChange(ModelAction.Deleted, message.Book.ToResource());
        }

        [NonAction]
        public void Handle(BookImportedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.Book, true));
        }

        [NonAction]
        public void Handle(TrackImportedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, message.BookInfo.Book.ToResource());
        }

        [NonAction]
        public void Handle(BookFileDeletedEvent message)
        {
            if (message.Reason == DeleteMediaFileReason.Upgrade)
            {
                return;
            }

            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.BookFile.Edition.Value.Book.Value, true));
        }

        private NzbDrone.Core.Books.Author TryGetAuthorById(int authorId)
        {
            if (authorId <= 0)
            {
                return null;
            }

            try
            {
                return _authorService.GetAuthor(authorId);
            }
            catch (NzbDrone.Core.Datastore.ModelNotFoundException)
            {
                return null;
            }
        }

        // API clients may identify an existing author by authorId alone. Give the add flow the
        // same minimal author object it accepts from search results.
        internal void PopulateAuthorFromAuthorId(BookResource bookResource)
        {
            if (bookResource == null || bookResource.Author != null || bookResource.AuthorId <= 0)
            {
                return;
            }

            var existingAuthor = TryGetAuthorById(bookResource.AuthorId);

            if (existingAuthor == null)
            {
                return;
            }

            bookResource.Author = new Readarr.Api.V1.Author.AuthorResource
            {
                Id = existingAuthor.Id,
                ForeignAuthorId = existingAuthor.ForeignAuthorId,
                AuthorName = existingAuthor.Name,
                QualityProfileId = existingAuthor.QualityProfileId,
                MetadataProfileId = existingAuthor.MetadataProfileId,
                Path = existingAuthor.Path,
                RootFolderPath = existingAuthor.RootFolderPath
            };
        }
    }
}
