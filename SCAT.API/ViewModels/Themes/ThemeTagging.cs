using System.Collections.Generic;

namespace SCAT.API.ViewModels.Themes
{
    public class ApplyThemesIn
    {
        public int ActivityId { get; set; }
        public List<ApplyThemeItemIn> Items { get; set; }

        public class ApplyThemeItemIn
        {
            public int ThemeTaggableId { get; set; }
            public List<string> ThemeTags { get; set; }
        }
    }

    public class RenameThemeIn
    {
        public string OldName { get; set; }
        public string NewName { get; set; }
    }

    public class ConsolidateThemesIn
    {
        public string NewName { get; set; }
        public List<string> OldNames { get; set; }
    }

    public class DeleteThemeIn
    {
        public List<string> Names { get; set; }
    }

    public class DeleteThemeOut
    {
        public int DeletedCount { get; set; }
        public List<string> DeletedNames { get; set; }
    }
}
