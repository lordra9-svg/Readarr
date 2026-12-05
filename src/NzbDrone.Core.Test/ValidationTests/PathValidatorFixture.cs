using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ValidationTests
{
    [TestFixture]
    public class PathValidatorFixture : CoreTest
    {
        private TestValidator<Author> _pathValidator;
        private TestValidator<Author> _folderValidator;

        [SetUp]
        public void Setup()
        {
            _pathValidator = new TestValidator<Author>
            {
                v => v.RuleFor(s => s.Path).SetValidator(new PathValidator())
            };

            _folderValidator = new TestValidator<Author>
            {
                v => v.RuleFor(s => s.Path).SetValidator(new FolderValidator())
            };
        }

        [TestCase(null)]
        [TestCase("")]
        public void path_validator_should_not_leave_the_placeholder_in_the_message(string path)
        {
            var author = Builder<Author>.CreateNew().With(s => s.Path = path).Build();

            var result = _pathValidator.Validate(author);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().ContainSingle();
            result.Errors[0].ErrorMessage.Should().NotContain("{path}");
            result.Errors[0].ErrorMessage.Should().Contain("absolute path");
        }

        [TestCase(null)]
        [TestCase("")]
        public void folder_validator_should_not_leave_the_placeholder_in_the_message(string path)
        {
            var author = Builder<Author>.CreateNew().With(s => s.Path = path).Build();

            var result = _folderValidator.Validate(author);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().ContainSingle();
            result.Errors[0].ErrorMessage.Should().NotContain("{path}");
            result.Errors[0].ErrorMessage.Should().Contain("absolute path");
        }

        [Test]
        public void should_show_the_invalid_path_in_the_message()
        {
            var author = Builder<Author>.CreateNew().With(s => s.Path = "relative/path").Build();

            var result = _pathValidator.Validate(author);

            result.IsValid.Should().BeFalse();
            result.Errors[0].ErrorMessage.Should().Contain("relative/path");
        }
    }
}
