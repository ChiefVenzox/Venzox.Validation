namespace Venzox.Validation.Internal
{
    internal static class MessageFormatter
    {
        public static string Format(string template, string displayName, object? propertyValue)
        {
            if (string.IsNullOrEmpty(template))
            {
                return template;
            }

            var formatted = template.Replace("{PropertyName}", displayName);
            formatted = formatted.Replace("{PropertyValue}", propertyValue?.ToString() ?? "null");
            return formatted;
        }
    }
}
