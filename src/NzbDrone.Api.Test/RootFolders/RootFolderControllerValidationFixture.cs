using System.Reflection;
using FluentAssertions;
using FluentValidation;
using NUnit.Framework;
using NzbDrone.Test.Common;
using Readarr.Api.V1.RootFolders;
using Readarr.Http.REST;

namespace NzbDrone.Api.Test.RootFolders
{
    [TestFixture]
    public class RootFolderControllerValidationFixture : TestBase<RootFolderController>
    {
        [TestCase(null, "Enter an absolute path to the library folder.")]
        [TestCase("", "Enter an absolute path to the library folder.")]
        [TestCase(" ", "Enter an absolute path to the library folder.")]
        [TestCase("invalid_path", "Invalid Path: 'invalid_path'. Provide a valid absolute path.")]
        public void should_explain_invalid_root_folder_path(string path, string expectedMessage)
        {
            var validator = GetSharedValidator();
            var resource = new RootFolderResource
            {
                Name = "Books",
                Path = path,
                OutputProfile = "default"
            };

            var result = validator.Validate(resource);

            result.Errors.Should().Contain(error =>
                error.PropertyName == nameof(RootFolderResource.Path) &&
                error.ErrorMessage == expectedMessage);
        }

        private IValidator<RootFolderResource> GetSharedValidator()
        {
            var property = typeof(RestController<RootFolderResource>)
                .GetProperty("SharedValidator", BindingFlags.Instance | BindingFlags.NonPublic);

            return (IValidator<RootFolderResource>)property.GetValue(Subject);
        }
    }
}
