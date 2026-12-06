using System;
using System.Text.Json;

namespace NzbDrone.Core.Messaging.Commands
{
    public static class CommandPayloadParser
    {
        /// <summary>
        /// Accepts both the flat API shape ({ "name": "...", "files": [...] }) and the
        /// command-resource shape ({ "name": "...", "body": { "files": [...] } }).
        /// Returns the JSON object that should be deserialized into the command type.
        /// </summary>
        public static string Normalize(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return body;
            }

            using var json = JsonDocument.Parse(body, new JsonDocumentOptions
            {
                AllowTrailingCommas = true
            });
            var element = json.RootElement;

            if (element.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in element.EnumerateObject())
                {
                    if (string.Equals(property.Name, "body", StringComparison.OrdinalIgnoreCase) &&
                        property.Value.ValueKind == JsonValueKind.Object)
                    {
                        return property.Value.GetRawText();
                    }
                }
            }

            return element.GetRawText();
        }
    }
}
