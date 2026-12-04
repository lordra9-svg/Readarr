using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Messaging
{
    [TestFixture]
    public class CommandPayloadParserFixture : TestBase
    {
        [TestCase(@"{ ""name"": ""ManualImport"", ""body"": { ""files"": [], ""importMode"": 1 } }")]
        [TestCase(@"{ ""name"": ""ManualImport"", ""Body"": { ""files"": [] } }")]
        [TestCase(@"{ ""name"": ""ManualImport"", ""body"": { ""files"": [] }, }")]
        [TestCase(@"{ ""name"": ""ManualImport"", ""files"": [] }")]
        public void should_normalize_flat_and_resource_shapes(string body)
        {
            using var json = JsonDocument.Parse(CommandPayloadParser.Normalize(body));

            json.RootElement.TryGetProperty("files", out _).Should().BeTrue();
            json.RootElement.TryGetProperty("body", out _).Should().BeFalse();
        }

        [Test]
        public void should_leave_an_empty_object_alone()
        {
            CommandPayloadParser.Normalize("{}").Should().Be("{}");
        }

        [Test]
        public void should_not_throw_on_blank_input()
        {
            CommandPayloadParser.Normalize(null).Should().BeNull();
            CommandPayloadParser.Normalize(string.Empty).Should().BeEmpty();
        }
    }
}
