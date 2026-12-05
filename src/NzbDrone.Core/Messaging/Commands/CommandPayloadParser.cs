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

            using var json = JsonDocument.Parse(body);
            var element = json.RootElement;

            if (element.ValueKind == JsonValueKind.Object &&
                element.TryGetProperty("body", out var nestedBody) &&
                nestedBody.ValueKind == JsonValueKind.Object)
            {
                return nestedBody.GetRawText();
            }

            return element.GetRawText();
        }
    }
}
