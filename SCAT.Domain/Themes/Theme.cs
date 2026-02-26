using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public class Theme
    {
        public int Id { get; set; }
        public int OwnerUtilityId { get; set; }
        public string Text { get; set; }
        public List<ThemeTaggableLink> TaggableLink { get; set; }

    }

    public class ThemeTaggable
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public List<ThemeTaggableLink> ThemesLink { get; set; }
    }

    // Using an explicit linking table in this relationship so that
    // access to the linking table is available for easy altering
    // of the multiple many:many relationships with one transaction.
    public class ThemeTaggableLink
    {
        public int Id { get; set; }

        [ForeignKey(nameof(ThemeTaggable))]
        public int ThemeTaggableId { get; set; }
        public ThemeTaggable ThemeTaggable { get; set; }

        [ForeignKey(nameof(Theme))]
        public int ThemeId { get; set; }
        public Theme Theme{ get; set; }
    }
}
