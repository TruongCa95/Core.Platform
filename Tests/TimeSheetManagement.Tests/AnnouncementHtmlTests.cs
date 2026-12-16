using Modules.Notification.Application.Services;
using Xunit;

namespace TimeSheetManagement.Tests
{
    public class AnnouncementHtmlTests
    {
        [Fact]
        public void Scripts_are_removed()
        {
            var clean = AnnouncementHtml.Sanitize("<p>Xin chào</p><script>alert(1)</script>");
            Assert.DoesNotContain("script", clean, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Xin chào", clean);
        }

        [Fact]
        public void Event_handlers_are_removed()
        {
            var clean = AnnouncementHtml.Sanitize("<p onclick=\"steal()\">Hi</p><img src=\"x\" onerror=\"steal()\">");
            Assert.DoesNotContain("onclick", clean, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("onerror", clean, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Javascript_links_are_removed()
        {
            var clean = AnnouncementHtml.Sanitize("<a href=\"javascript:steal()\">click</a>");
            Assert.DoesNotContain("javascript:", clean, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Formatting_is_kept()
        {
            var clean = AnnouncementHtml.Sanitize("<h2>Nghỉ lễ</h2><p><strong>Quan trọng</strong> <em>nhé</em></p><ul><li>Một</li></ul>");
            Assert.Contains("<h2>", clean);
            Assert.Contains("<strong>", clean);
            Assert.Contains("<ul>", clean);
        }

        [Fact]
        public void Links_open_in_a_new_tab_without_access_to_the_opener()
        {
            var clean = AnnouncementHtml.Sanitize("<a href=\"https://example.com\">site</a>");
            Assert.Contains("target=\"_blank\"", clean);
            Assert.Contains("noopener", clean);
        }

        [Theory]
        [InlineData("<p><br></p>")]
        [InlineData("<p> </p>")]
        [InlineData("")]
        public void An_empty_editor_has_no_visible_text(string html)
            => Assert.Equal(string.Empty, AnnouncementHtml.PlainText(AnnouncementHtml.Sanitize(html)));
    }
}
