using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCAT.API.Services.Reports
{
    public static class ReportTools
    {
        public static string QQ(string x)
        {
            if (x == null) x = string.Empty;
            return "\"" + x.Replace('"', '\'') + "\"";
        }

        public static string CalculatedValueFormat(double val, int precision = 2)
        {
            string format = string.Format("{{0:F{0}}}", precision);
            return string.Format(format, Math.Round(val, precision, MidpointRounding.AwayFromZero));
        }

        public static string CalculatedValueFormat(int val)
        {
            return string.Format("{0:N0}", val);
        }

        public static void EnsureRatingLabels(Assessment activity)
        {
            if (string.IsNullOrEmpty(activity.RatingPositiveLabel)) activity.RatingPositiveLabel = ActivityConstants.PositiveLabel;
            if (string.IsNullOrEmpty(activity.RatingNeutralLabel)) activity.RatingNeutralLabel = ActivityConstants.NeutralLabel;
            if (string.IsNullOrEmpty(activity.RatingNegativeLabel)) activity.RatingNegativeLabel = ActivityConstants.NegativeLabel;
        }

        public static string ThreePointText(Assessment activity, ActivityConstants.ThreePointScale? rating)
        {
            if (rating == null) return string.Empty;
            return rating switch
            {
                ActivityConstants.ThreePointScale.Negative => activity.RatingNegativeLabel,
                ActivityConstants.ThreePointScale.Neutral => activity.RatingNeutralLabel,
                ActivityConstants.ThreePointScale.Positive => activity.RatingPositiveLabel,
                _ => string.Empty
            };
        }

        public static string CollectThemes(Domain.ThemeTaggable tt)
        {
            StringBuilder themes = new();
            if (tt.ThemesLink != null)
            {
                foreach (var ttlink in tt.ThemesLink.OrderBy(x => x.Theme.Text))
                {
                    if (ttlink != null
                        && ttlink.Theme != null
                        && !string.IsNullOrEmpty(ttlink.Theme.Text))
                    {
                        themes.Append($"<{ttlink.Theme.Text}>");
                    }
                }
            }
            return QQ(themes.ToString());
        }

        public static string CollectInterviewers(InterviewResponse response)
        {
            StringBuilder names = new();

            if (response.Interviewers != null)
            {
                foreach (var member in response.Interviewers.OrderBy(x => x.Member.Email))
                {
                    names.Append($"<{member.Member.Email}>");
                }
            }
            return QQ(names.ToString());
        }

        public static int ValueOrDefault(IsfLevel2 isfLevel2)
        {
            return isfLevel2 != null ? isfLevel2.Id : 0;
        }

        public static int ValueOrDefault(IsfLevel1 isfLevel1)
        {
            return isfLevel1 != null ? isfLevel1.Id : 0;
        }
    }
}
