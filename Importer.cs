using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PressSharper;

namespace WordPressToOUCampus
{
    public static class Importer
    {
        // cleans slugs to prevent directory traversal and invalid filenames
        internal static string SanitizeSlug(string slug)
        {
            if (string.IsNullOrWhiteSpace(slug))
                return "untitled";

            slug = slug.ToLowerInvariant()
                       .Replace("_", "-")
                       .Replace(" ", "-");
            // strip any slashes or backslashes
            slug = Regex.Replace(slug, "[\\/]+", "");
            // remove dot sequences
            slug = Regex.Replace(slug, "\\.+", "");
            // keep only a-z,0-9 and hyphen
            slug = Regex.Replace(slug, "[^0-9a-z\-]", "");
            slug = slug.Trim('-');
            if (slug.Length == 0)
                return "untitled";
            return slug;
        }

        public static void ImportPosts(IEnumerable<Post> posts, string postTemplate, string outputDirectory)
        {
            string template = postTemplate;

            foreach (var post in posts)
            {
                string outputFile = template;

                // replace template fields
                outputFile = outputFile.Replace("{{post-date}}", post.PublishDate.ToString("MM/dd/yyyy hh:mm:ss tt"));
                outputFile = outputFile.Replace("{{post-excerpt}}", post.Excerpt);
                outputFile = outputFile.Replace("{{post-author}}", post.Author.DisplayName);
                outputFile = outputFile.Replace("{{post-author-email}}", post.Author.Email);
                outputFile = outputFile.Replace("{{post-tags}}", string.Join(",", post.Tags.Select(t => t.Name)));
                outputFile = outputFile.Replace("{{post-image-display}}", post.FeaturedImage != null ? "img" : "none");
                outputFile = outputFile.Replace("{{post-image-src}}", post.FeaturedImage?.Url.Replace("localhost/greenandgold", "greenandgold.uaa.alaska.edu"));
                outputFile = outputFile.Replace("{{post-image-alt}}", post.FeaturedImage?.Title);

                // change category "University News" to Impact
                int catIndex = post.Categories.FindIndex(c => c.Name == "University News");
                if (catIndex >= 0)
                    post.Categories[catIndex] = new Category { Name = "Impact" };

                // change category "Seawolf Weekly" to "Seawolf Monthly"
                catIndex = post.Categories.FindIndex(c => c.Name == "Seawolf Weekly");
                if (catIndex >= 0)
                    post.Categories[catIndex] = new Category { Name = "Seawolf Monthly" };

                // map post categories
                var categories = new Dictionary<string, string>
                {
                    { "Announcements", "Seawolf Daily - Announcements" },
                    { "Special", "Seawolf Daily - Special" },
                    { "Classifieds", "Seawolf Daily - Classifieds" },
                    { "Graphic Advertisement", "Seawolf Daily - Graphics Advertisements" },
                    { "Human Resources", "Seawolf Daily - Human Resources" },
                    { "Opportunities", "Seawolf Daily - Opportunities" },
                    { "Student News", "Seawolf Student - Student News" },
                    { "Student Opportunities", "Seawolf Student - Student Opportunities" },
                    { "UAA News", "Seawolf Student - UAA News" },
                    { "Featured", "Web - Featured" },
                    { "Impact", "Web - Impact" },
                    { "I Am UAA", "Web - I am UAA" },
                    { "Research", "Web - Research" }
                };

                string postCategories = "";
                foreach (string key in categories.Keys)
                {
                    postCategories += $"<option value=\"{key}\" selected=\"{post.Categories.Any(c => c.Name.Equals(key, StringComparison.OrdinalIgnoreCase)).ToString().ToLower()}\">{categories[key]}</option>\n\t\t\t";
                }

                outputFile = outputFile.Replace("{{post-categories}}", postCategories);

                // map post publications
                var publications = new Dictionary<string, string>
                {
                    { "Alumni Howl", "Alumni Howl" },
                    { "College of Fellows", "College of Fellows" },
                    { "Seawolf Daily", "Seawolf Daily" },
                    { "Seawolf Student", "Seawolf Student" },
                    { "Seawolf Monthly", "Seawolf Monthly" },
                    { "Web", "Web" }
                };

                string postPublications = "";
                foreach (string key in publications.Keys)
                {
                    postPublications += $"<option value=\"{key}\" selected=\"{post.Categories.Any(c => c.Name.Equals(key, StringComparison.OrdinalIgnoreCase)).ToString().ToLower()}\">{publications[key]}</option>\n\t\t\t";
                }

                outputFile = outputFile.Replace("{{post-publications}}", postPublications);

                // cleanup HTML encoding in title
                string postTitle = post.Title;
                postTitle = postTitle.Replace(" & ", " &amp; ");
                outputFile = outputFile.Replace("{{post-title}}", postTitle);

                // cleanup HTML encoding & other special characters in body
                string postBody = post.Body;
                postBody = postBody.Replace(" & ", " &amp; ");
                postBody = postBody.Replace('\u2013', '-');
                postBody = postBody.Replace('\u2014', '-');
                postBody = postBody.Replace('\u2015', '-');
                postBody = postBody.Replace('\u2017', '_');
                postBody = postBody.Replace('\u2018', '\'');
                postBody = postBody.Replace('\u2019', '\'');
                postBody = postBody.Replace('\u201a', ',');
                postBody = postBody.Replace('\u201b', '\'');
                postBody = postBody.Replace('\u201c', '\"');
                postBody = postBody.Replace('\u201d', '\"');
                postBody = postBody.Replace('\u201e', '\"');
                postBody = postBody.Replace("\u2026", "...");
                postBody = postBody.Replace('\u2032', '\'');
                postBody = postBody.Replace('\u2033', '\"');

                // remove empty paragraphs
                postBody = Regex.Replace(postBody, "\\r?\\n&nbsp;\\r?\\n", "");

                // fix missing <p> tags in body. temporarily insert as [p] so they don't interfere with other replacements.
                postBody = "[p]" + postBody + "[/p]";
                postBody = Regex.Replace(postBody, "\\r?\\n<(h2|h3|h4|h5|h6|ul|ol)>", "[/p]\r\n<$1>");
                postBody = Regex.Replace(postBody, "</(h2|h3|h4|h5|h6|ul|ol)>\\r?\\n", "</$1>\r\n[p]");
                postBody = Regex.Replace(postBody, "\\r?\\n\\r?\\n", "[/p]\r\n[p]");

                // finally, replace [p] with actual <p> tag
                postBody = postBody.Replace("[p]", "<p>");
                postBody = postBody.Replace("[/p]", "</p>");

                // remove any explicit height/width declarations
                postBody = Regex.Replace(postBody, "\\s+width=\"[0-9]+\"", "");
                postBody = Regex.Replace(postBody, "\\s+height=\"[0-9]+\"", "");

                // replace [caption] shortcodes with <div>
                if (postBody.Contains("[caption"))
                {
                    postBody = postBody.Replace("<p>[caption", "[caption");
                    postBody = postBody.Replace("[/caption]</p>", "[/caption]");
                    postBody = postBody.Replace("[caption", "<div");
                    postBody = Regex.Replace(postBody, "align=\"(?<align>[a-z]+)\"\\]", "class=\"${align} image-caption\">");
                    postBody = Regex.Replace(postBody, "</a>(?<caption>.*)\\[/caption\\]", "</a><p class=\"image-caption\"><small>${caption}</small></p></div>"); // image w/ link
                    postBody = Regex.Replace(postBody, "/>(?<caption>.*)\\[/caption\\]", "/><p class=\"image-caption\"><small>${caption}</small></p></div>"); // image w/o link
                }

                // change alignment classes
                postBody = postBody.Replace("class=\"align", "class=\"");

                outputFile = outputFile.Replace("{{post-body}}", postBody);

                // ensure output root for posts exists
                string postDirectory = Path.Combine(outputDirectory, "posts");
                Directory.CreateDirectory(postDirectory);

                // sanitize slug (fall back to title if necessary)
                string rawSlug = post.Slug;
                if (string.IsNullOrWhiteSpace(rawSlug))
                    rawSlug = post.Title;
                string postSlug = SanitizeSlug(rawSlug);

                // if slug is just numeric, derive from title as before
                if (int.TryParse(postSlug, out int postId))
                {
                    postSlug = SanitizeSlug(post.Title);
                }

                string filePath = Path.Combine(postDirectory, postSlug + ".pcf");

                // validate path remains under the intended root
                string fullFilePath = Path.GetFullPath(filePath);
                string expectedRoot = Path.GetFullPath(postDirectory) + Path.DirectorySeparatorChar;
                if (!fullFilePath.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase))
                {
                    // unsafe path - skip this post
                    continue;
                }

                File.WriteAllText(fullFilePath, outputFile);
                File.SetLastWriteTime(fullFilePath, post.PublishDate);
            }
        }

        public static void ImportPages(IEnumerable<Page> pages, string pageTemplate, string outputDirectory)
        {
            string template = pageTemplate;

            foreach (var page in pages)
            {
                string outputFile = template;

                // cleanup HTML encoding in title
                string pageTitle = page.Title;
                pageTitle = pageTitle.Replace(" & ", " &amp; ");
                outputFile = outputFile.Replace("{{page-title}}", pageTitle);

                // cleanup HTML encoding in body
                string postBody = page.Body;
                postBody = postBody.Replace(" & ", " &amp; ");
                outputFile = outputFile.Replace("{{page-body}}", postBody);

                // determine page root and create it
                string pageRoot = Path.Combine(outputDirectory, "pages");
                Directory.CreateDirectory(pageRoot);

                // build parent chain using sanitized slugs
                string pageDir = pageRoot;
                if (page.ParentId != null)
                {
                    Page current = page;
                    while (true)
                    {
                        Page parent = pages.SingleOrDefault(p => p.Id == current.ParentId);
                        if (parent == null)
                            break;
                        string parentSlug = SanitizeSlug(parent.Slug ?? parent.Title);
                        pageDir = Path.Combine(pageDir, parentSlug);
                        current = parent;
                    }
                }

                // sanitize own slug/title
                string pageSlug = SanitizeSlug(page.Slug ?? page.Title);

                string filePath;
                if (pages.Any(p => p.ParentId == page.Id)) // has children
                {
                    pageDir = Path.Combine(pageDir, pageSlug);
                    Directory.CreateDirectory(pageDir);
                    filePath = Path.Combine(pageDir, "index.pcf");
                }
                else
                {
                    Directory.CreateDirectory(pageDir);
                    filePath = Path.Combine(pageDir, pageSlug + ".pcf");
                }

                // validate path
                string fullFilePath = Path.GetFullPath(filePath);
                string expectedRoot = Path.GetFullPath(pageRoot) + Path.DirectorySeparatorChar;
                if (!fullFilePath.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase))
                {
                    continue; // skip unsafe
                }

                File.WriteAllText(fullFilePath, outputFile);
                File.SetLastWriteTime(fullFilePath, page.PublishDate);
            }
        }
    }
}
