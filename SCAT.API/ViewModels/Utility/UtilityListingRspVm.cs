namespace SCAT.API.ViewModels.Utility
{
    public class UtilityListingRspVm
    {
        public int UtilityId { get; set; }
        public string ShortName { get; set; }
        public string LongName { get; set; }
        public int PreferredIsfId { get; set; }
        public string PreferredIsfName { get; set; }
        public string RatingNegativeLabel { get; set; }
        public string RatingNeutralLabel { get; set; }
        public string RatingPositiveLabel { get; set; }
    }
}
