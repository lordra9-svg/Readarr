using FluentValidation.Validators;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Validation
{
    public class FolderValidator : PropertyValidator
    {
        protected override string GetDefaultMessageTemplate() => "Invalid Path: '{path}'. Provide a valid absolute path.";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            var path = context.PropertyValue?.ToString() ?? string.Empty;

            // Populate the argument even for null/empty input; otherwise the user sees a
            // literal "{path}" in the form.
            context.MessageFormatter.AppendArgument("path", path);

            if (path.IsNullOrWhiteSpace())
            {
                return false;
            }

            return path.IsPathValid(PathValidationType.CurrentOs);
        }
    }
}
