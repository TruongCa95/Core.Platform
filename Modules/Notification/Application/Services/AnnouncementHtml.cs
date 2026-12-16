using Ganss.Xss;

namespace Modules.Notification.Application.Services
{
    /// <summary>
    /// Cleans the HTML an admin writes in the announcement editor. It is shown to every recipient and mailed to them,
    /// so anything that can run code (scripts, event handlers, javascript: links, ...) is removed before it is stored.
    /// </summary>
    public static class AnnouncementHtml
    {
        private static readonly HtmlSanitizer Sanitizer = Create();

        public static string Sanitize(string? html) => Sanitizer.Sanitize(html ?? string.Empty).Trim();

        /// <summary>The visible text of the HTML; empty for markup such as an empty editor's "&lt;p&gt;&lt;br&gt;&lt;/p&gt;".</summary>
        public static string PlainText(string html) =>
            new AngleSharp.Html.Parser.HtmlParser().ParseDocument(html).Body?.TextContent.Trim() ?? string.Empty;

        private static HtmlSanitizer Create()
        {
            var sanitizer = new HtmlSanitizer();
            // Links open in a new tab and cannot reach back into the opener.
            sanitizer.PostProcessNode += (_, e) =>
            {
                if (e.Node is AngleSharp.Html.Dom.IHtmlAnchorElement anchor)
                {
                    anchor.SetAttribute("target", "_blank");
                    anchor.SetAttribute("rel", "noopener noreferrer");
                }
            };
            return sanitizer;
        }
    }
}
