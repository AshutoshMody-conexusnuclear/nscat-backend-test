using Microsoft.EntityFrameworkCore;

using SCAT.API.Repositories;
using SCAT.API.Services.Reports.RTIR;
using SCAT.Data;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using RT = SCAT.API.Services.Reports.ReportTools;

namespace SCAT.API.Services.Reports.RTIR
{
    public class TallyKey
    {
        public int IsfId { get; private set; }
        public int IsfLevel1Id { get; private set; }
        public int IsfLevel2Id { get; private set; }

        public string IsfName { get; private set; }
        public string IsfL1ShortName { get; private set; }
        public string IsfL1LongName { get; private set; }
        public string IsfL2ShortName { get; private set; }
        public string IsfL2LongName { get; private set; }

        public int QuestionPoolId { get; private set; }
        public string QuestionText { get; private set; }

        public int Hash { get; private set; }

        public enum TallyType
        {
            ForDetail = 0,
            ForSummary
        }

        public static IEqualityComparer<TallyKey> MakeComparer(TallyType type)
        {
            switch (type)
            {
                case TallyType.ForDetail:
                    return new TallyKey.DetailEqualityComparer();
                case TallyType.ForSummary:
                    return new TallyKey.SummaryEqualityComparer();
                default:
                    break;
            }
            throw new Exception("Programming Error");
        }

        public TallyKey(InterviewElement ie, TallyKey.TallyType tallyType)
        {
            this.IsfId = ie.IsfId ?? 0;
            this.IsfLevel1Id = ie.IsfLevel1Id ?? 0;
            this.IsfLevel2Id = ie.IsfLevel2Id ?? 0;

            this.QuestionPoolId = ie.QuestionPool.Id;
            this.QuestionText = ie.QuestionPool.QuestionText;

            if (ie.Isf != null) this.IsfName = ie.Isf.Name;
            else this.IsfName = string.Empty; 

            if (ie.IsfLevel1 != null)
            {
                this.IsfL1ShortName = ie.IsfLevel1.ShortName ?? string.Empty;
                this.IsfL1LongName = ie.IsfLevel1.LongName ?? string.Empty;
            }
            else
            {
                this.IsfL1ShortName = string.Empty;
                this.IsfL1LongName = string.Empty;
            }

            if (ie.IsfLevel2 != null)
            {
                this.IsfL2ShortName = ie.IsfLevel2.ShortName ?? string.Empty;
                this.IsfL2LongName = ie.IsfLevel2.LongName ?? string.Empty;
            }
            else
            {
                this.IsfL2ShortName = string.Empty;
                this.IsfL2LongName = string.Empty;
            }

            if (tallyType == TallyType.ForDetail)
            {
                Hash = Tuple
                    .Create(this.IsfId, this.IsfLevel1Id, this.IsfLevel2Id, this.QuestionPoolId)
                    .GetHashCode();
            }
            else
            {
                Hash = Tuple
                    .Create(this.IsfId, this.IsfLevel1Id, this.IsfLevel2Id)
                    .GetHashCode();
            }
        }

        public class SummaryEqualityComparer : IEqualityComparer<TallyKey>
        {
            public bool Equals(TallyKey x, TallyKey y)
            {
                return x.IsfId == y.IsfId
                    && x.IsfLevel1Id == y.IsfLevel1Id
                    && x.IsfLevel2Id == y.IsfLevel2Id;
            }

            public int GetHashCode([DisallowNull] TallyKey obj)
            {
                return obj.Hash;
            }
        }

        public class DetailEqualityComparer : IEqualityComparer<TallyKey>
        {
            public bool Equals(TallyKey x, TallyKey y)
            {
                return x.QuestionPoolId == y.QuestionPoolId;
            }

            public int GetHashCode([DisallowNull] TallyKey obj)
            {
                return obj.Hash;
            }
        }
    }

    public class Cell
    {
        public int positiveCount;
        public int neutralCount;
        public int negativeCount;
        public int unratedCount;

        public void Tally(InterviewResponseElement answer)
        {
            if (answer == null) return;
            switch (answer.Rating)
            {
                case null:
                    ++unratedCount;
                    break;
                case ActivityConstants.ThreePointScale.Negative:
                    ++negativeCount;
                    break;
                case ActivityConstants.ThreePointScale.Neutral:
                    ++neutralCount;
                    break;
                case ActivityConstants.ThreePointScale.Positive:
                    ++positiveCount;
                    break;
            }
        }
    }

    public class Report
    {
        public Report(Assessment activity, RtirDetail detail, RtirSummary summary)
        {
            ActivityTitle = activity.Title;
            PositiveText = activity.RatingPositiveLabel;
            NeutralText = activity.RatingNeutralLabel;
            NegativeText = activity.RatingNegativeLabel;
            Summary = summary;
            Detail = detail;
        }

        public string ActivityTitle { get; set; }
        public string PositiveText { get; set; }
        public string NegativeText { get; set; }
        public string NeutralText { get; set; }

        public RtirDetail Detail { get; set; }
        public RtirSummary Summary { get; set; }
    }

    public class RtirDetail
    {
        public RtirDetail()
        {
            Level1Items = new();
        }

        public List<Level1> Level1Items { get; set; }

        public class Level1
        {
            public Level1(TallyKey tk)
            {
                LongName = tk.IsfL1LongName;
                ShortName = tk.IsfL1ShortName;
                Level2Items = new();        
            }

            public string LongName { get; set; }
            public string ShortName { get; set; }
            public List<Level2> Level2Items { get; set; }
        }

        public class Level2
        {
            public Level2(TallyKey tk)
            {
                LongName = tk.IsfL2LongName;
                ShortName = tk.IsfL2ShortName;
                Questions = new();
            }

            public string LongName { get; set; }
            public string ShortName { get; set; }

            public List<Question> Questions { get; set; }
        }

        public class Question
        {
            public Question(TallyKey tk, Cell cell)
            {
                QuestionText = tk.QuestionText;
                QuestionPoolId = tk.QuestionPoolId;

                PositiveCount = cell.positiveCount;
                NeutralCount = cell.neutralCount;
                NegativeCount = cell.negativeCount;

                UnratedCount = cell.unratedCount;
                RatedCount = cell.positiveCount + cell.neutralCount + cell.negativeCount;
                if (RatedCount > 0)
                {
                    PositivePcent = (double)PositiveCount / (double)RatedCount * 100.0;
                    NeutralPcent = (double)NeutralCount / (double)RatedCount * 100.0;
                    NegativePcent = (double)NegativeCount / (double)RatedCount * 100.0;
                }
            }

            public string QuestionText { get; set; }
            public int QuestionPoolId { get; set; }
            public int PositiveCount { get; set; }
            public int NeutralCount { get; set; }
            public int NegativeCount { get; set; }
            public int UnratedCount { get; set; }
            public int RatedCount { get; set; }
            public double NegativePcent { get; set; }
            public double NeutralPcent { get; set; }
            public double PositivePcent { get; set; }
        }
    }

    public class RtirSummary
    {
        public RtirSummary()
        {
            Level1Items = new();
        }

        public int PositiveCount { get; set; }
        public int NeutralCount { get; set; }
        public int NegativeCount { get; set; }
        public int DatapointCount { get; set; }

        public void Accumulate(Cell cell)
        {
            PositiveCount += cell.positiveCount;
            NegativeCount += cell.negativeCount;
            NeutralCount += cell.neutralCount;
            DatapointCount += cell.negativeCount + cell.neutralCount + cell.positiveCount;
        }

        public List<Level1> Level1Items { get; set; }


        public class Level1
        {
            public Level1(TallyKey tsk, Cell cell)
            {
                LongName = tsk.IsfL1LongName;
                ShortName = tsk.IsfL1ShortName;
                Accumulate(cell);
                Level2Items = new();
            }

            public void Accumulate(Cell cell)
            {
                PositiveCount += cell.positiveCount;
                NeutralCount += cell.neutralCount;
                NegativeCount += cell.negativeCount;
                RatedCount += cell.positiveCount + cell.neutralCount + cell.negativeCount;
                UnratedCount += cell.unratedCount;
            }
            public void CalculatePercentages()
            {
                if (RatedCount > 0)
                {
                    PositivePcent = (double)PositiveCount / (double)RatedCount * 100.0;
                    NeutralPcent = (double)NeutralCount / (double)RatedCount * 100.0;
                    NegativePcent = (double)NegativeCount / (double)RatedCount * 100.0;
                }
            }

        public string LongName { get; set; }
            public string ShortName { get; set; }
            public int PositiveCount { get; set; }
            public int NeutralCount { get; set; }
            public int NegativeCount { get; set; }
            public int UnratedCount { get; set; }
            public int RatedCount { get; set; }
            public double NegativePcent { get; set; }
            public double NeutralPcent { get; set; }
            public double PositivePcent { get; set; }
            public List<Level2> Level2Items { get; set; }
        }

        public class Level2
        {
            public Level2(TallyKey tsk, Cell cell)
            {
                LongName = tsk.IsfL2LongName;
                ShortName = tsk.IsfL2ShortName;
                PositiveCount = cell.positiveCount;
                NeutralCount = cell.neutralCount;
                NegativeCount = cell.negativeCount;
                RatedCount = cell.negativeCount + cell.neutralCount + cell.positiveCount;
                UnratedCount = cell.unratedCount;
                if (RatedCount > 0)
                {
                    PositivePcent = (double)cell.positiveCount / (double)RatedCount * 100.0;
                    NeutralPcent = (double)cell.neutralCount / (double)RatedCount * 100.0;
                    NegativePcent = (double)cell.negativeCount / (double)RatedCount * 100.0;
                }
            }

            public string LongName { get; set; }
            public string ShortName { get; set; }
            public int PositiveCount { get; set; }
            public int NeutralCount { get; set; }
            public int NegativeCount { get; set; }
            public int UnratedCount { get; set; }
            public int RatedCount { get; set; }
            public double NegativePcent { get; set; }
            public double NeutralPcent { get; set; }
            public double PositivePcent { get; set; }
        }
    }
}

namespace SCAT.API.Services.Reports
{
    public class RealTimeInterviewResults
    {
        private readonly ScatDbContext dbContext;
        private int activityId;
        private Assessment activity;
        private Dictionary<TallyKey, Cell> tallySummary;
        private Dictionary<TallyKey, Cell> tallyDetail;
        private Report report;
        public string ActivityTitle { get; private set; }

        public RealTimeInterviewResults(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task RunReport(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);
            activity = await ActivityRepo.FindActivity(activityId, user, isUtilityAdmin, dbContext);
            await RunReport();
        }

        public async Task RunReport(int activityId)
        {
            activity = await dbContext.Assessment
                .Where(a => a.Id == activityId)
                .FirstOrDefaultAsync();
            await RunReport();
        }

        private async Task RunReport()
        {
            if (activity == null)
            {
                ScatException.Throw("No such activity or not accessible.", ScatException.ErrorCode.BadRequest);
            }
            activityId = activity.Id;
            ActivityTitle = activity.Title;
            RT.EnsureRatingLabels(activity);
            tallySummary = new(TallyKey.MakeComparer(TallyKey.TallyType.ForSummary));
            tallyDetail = new(TallyKey.MakeComparer(TallyKey.TallyType.ForDetail));

            await RunTally();

            report = new Report(activity, MakeReportDetail(), MakeReportSummary());
        }

        public Report Results()
        {
            return report;
        }

        public MemoryStream CsvResults()
        {
            MemoryStream memoryStream = new();
            StreamWriter csv = new(memoryStream);

            csv.WriteLine($"{RT.QQ("Detail Report by Question")},");
            csv.WriteLine(
                $"{RT.QQ("Trait Short Name")}," +
                $"{RT.QQ("Trait Long Name")}," +
                $"{RT.QQ("Attribute Short Name")}," +
                $"{RT.QQ("Attribute Long Name")}," +
                $"{RT.QQ("Question Text")}," +
                $"{RT.QQ(string.Format("{0} Count", activity.RatingNegativeLabel))}," +
                $"{RT.QQ(string.Format("{0} Count", activity.RatingNeutralLabel))}," +
                $"{RT.QQ(string.Format("{0} Count", activity.RatingPositiveLabel))}," +
                $"{RT.QQ("Rated Count")}," +
                $"{RT.QQ("Unrated Count")}," +
                $"{RT.QQ(string.Format("{0} %", activity.RatingNegativeLabel))}," +
                $"{RT.QQ(string.Format("{0} %", activity.RatingNeutralLabel))}," +
                $"{RT.QQ(string.Format("{0} %", activity.RatingPositiveLabel))},");

            foreach (var level1 in report.Detail.Level1Items)
            {
                foreach (var level2 in level1.Level2Items)
                {
                    foreach (var q in level2.Questions)
                    {
                        csv.WriteLine(
                            $"{RT.QQ(level1.ShortName)}," +
                            $"{RT.QQ(level1.LongName)}," +
                            $"{RT.QQ(level2.ShortName)}," +
                            $"{RT.QQ(level2.LongName)}," + 
                            $"{RT.QQ(q.QuestionText)}," +
                            $"{q.NegativeCount}," +
                            $"{q.NeutralCount}," +
                            $"{q.PositiveCount}," +
                            $"{q.RatedCount}," +
                            $"{q.UnratedCount}," +
                            $"{RT.CalculatedValueFormat(q.NegativePcent)}," +
                            $"{RT.CalculatedValueFormat(q.NeutralPcent)}," +
                            $"{RT.CalculatedValueFormat(q.PositivePcent)},");
                    }
                }
            }

            csv.WriteLine($"{RT.QQ("Summary Report by ISF")},");
            csv.WriteLine(
                $"{RT.QQ("Trait Short Name")}," +
                $"{RT.QQ("Trait Long Name")}," +
                $"{RT.QQ(string.Format("{0} Count", activity.RatingNegativeLabel))}," +
                $"{RT.QQ(string.Format("{0} Count", activity.RatingNeutralLabel))}," +
                $"{RT.QQ(string.Format("{0} Count", activity.RatingPositiveLabel))}," +
                $"{RT.QQ("Rated Count")}," +
                $"{RT.QQ("Unrated Count")}," +
                $"{RT.QQ(string.Format("{0} %", activity.RatingNegativeLabel))}," +
                $"{RT.QQ(string.Format("{0} %", activity.RatingNeutralLabel))}," +
                $"{RT.QQ(string.Format("{0} %", activity.RatingPositiveLabel))}," +
                $"{RT.QQ("Attribute Short Name")}," +
                $"{RT.QQ("Attribute Long Name")}," +
                $"{RT.QQ(string.Format("{0} Count", activity.RatingNegativeLabel))}," +
                $"{RT.QQ(string.Format("{0} Count", activity.RatingNeutralLabel))}," +
                $"{RT.QQ(string.Format("{0} Count", activity.RatingPositiveLabel))}," +
                $"{RT.QQ("Rated Count")}," +
                $"{RT.QQ("Unrated Count")}," +
                $"{RT.QQ(string.Format("{0} %", activity.RatingNegativeLabel))}," +
                $"{RT.QQ(string.Format("{0} %", activity.RatingNeutralLabel))}," +
                $"{RT.QQ(string.Format("{0} %", activity.RatingPositiveLabel))},");

            foreach (var level1 in report.Summary.Level1Items)
            {
                if (level1.Level2Items.Count > 0)
                {
                    foreach (var level2 in level1.Level2Items)
                    {
                        WriteDetail(csv, level1, level2);
                        csv.WriteLine();
                    }
                }
                else
                {
                    WriteDetail(csv, level1);
                    csv.WriteLine();
                }
            }

            csv.WriteLine($"{RT.QQ("Summary Totals")},");
            csv.WriteLine($"{report.Summary.PositiveCount},{RT.QQ(activity.RatingPositiveLabel)}");
            csv.WriteLine($"{report.Summary.NeutralCount},{RT.QQ(activity.RatingNeutralLabel)}");
            csv.WriteLine($"{report.Summary.NegativeCount},{RT.QQ(activity.RatingNegativeLabel)}");
            csv.WriteLine($"{report.Summary.DatapointCount},Total Data Points");

            csv.Flush();
            return memoryStream;
        }

        private static void WriteDetail(StreamWriter csv, RtirSummary.Level1 level1)
        {
            csv.Write(
                $"{RT.QQ(level1.ShortName)}," +
                $"{RT.QQ(level1.LongName)}," +
                $"{level1.NegativeCount}," +
                $"{level1.NeutralCount}," +
                $"{level1.PositiveCount}," +
                $"{level1.RatedCount}," +
                $"{level1.UnratedCount}," +
                $"{RT.CalculatedValueFormat(level1.NegativePcent)}," +
                $"{RT.CalculatedValueFormat(level1.NeutralPcent)}," +
                $"{RT.CalculatedValueFormat(level1.PositivePcent)},");
        }

        private static void WriteDetail(StreamWriter csv, RtirSummary.Level2 level2)
        {
            csv.Write(
                $"{RT.QQ(level2.ShortName)}," +
                $"{RT.QQ(level2.LongName)}," +
                $"{level2.NegativeCount}," +
                $"{level2.NeutralCount}," +
                $"{level2.PositiveCount}," +
                $"{level2.RatedCount}," +
                $"{level2.UnratedCount}," +
                $"{RT.CalculatedValueFormat(level2.NegativePcent)}," +
                $"{RT.CalculatedValueFormat(level2.NeutralPcent)}," +
                $"{RT.CalculatedValueFormat(level2.PositivePcent)},");
        }

        private static void WriteDetail(StreamWriter csv, RtirSummary.Level1 level1, RtirSummary.Level2 level2)
        {
                WriteDetail(csv, level1);
                WriteDetail(csv, level2);
        }

        private RtirDetail MakeReportDetail()
        {
            RtirDetail ritrDetail = new();

            RtirDetail.Level1 level1 = null;
            RtirDetail.Level2 level2 = null;
            int previousLevel1 = 0;
            int previousLevel2 = 0;

            var tallyKeys = CollectTallyKeys(tallyDetail);
            foreach (var tk in tallyKeys)
            {
                if (level1 == null) level1 = new(tk);
                if (level2 == null) level2 = new(tk);

                Cell cell = tallyDetail[tk];
                RtirDetail.Question question = new(tk, cell);

                if (tk.IsfLevel2Id != previousLevel2 || tk.IsfLevel1Id != previousLevel1)
                {
                    level2 = new(tk);
                    if (tk.IsfLevel1Id != previousLevel1)
                    {
                        level1 = new(tk);
                        ritrDetail.Level1Items.Add(level1);
                    }
                    level1.Level2Items.Add(level2);
                }
                level2.Questions.Add(question);

                previousLevel1 = tk.IsfLevel1Id;
                previousLevel2 = tk.IsfLevel2Id;
            }

            return ritrDetail;
        }

        private RtirSummary MakeReportSummary()
        {
            RtirSummary rtirSummary = new();

            int previousLevel1 = 0;
            RtirSummary.Level1 level1 = null;

            var tallyKeys = CollectTallyKeys(tallySummary);
            foreach (var tk in tallyKeys)
            {
                Cell cell = tallySummary[tk];
                rtirSummary.Accumulate(cell);

                if (level1 == null || tk.IsfLevel1Id != previousLevel1)
                {
                    previousLevel1 = tk.IsfLevel1Id;

                    if (level1 != null)
                    {
                        level1.CalculatePercentages();
                    }
                    level1 = new(tk, cell);

                    rtirSummary.Level1Items.Add(level1);
                    if (tk.IsfLevel2Id != 0)
                    {
                        RtirSummary.Level2 level2 = new(tk, cell);
                        level1.Level2Items.Add(level2);
                    }
                }
                else
                {
                    level1.Accumulate(cell);
                    if (tk.IsfLevel2Id != 0)
                    {
                        RtirSummary.Level2 level2 = new(tk, cell);
                        level1.Level2Items.Add(level2);
                    }
                }
            }
            if (level1 != null)
            {
                level1.CalculatePercentages();
            }
            return rtirSummary;
        }

        private static List<TallyKey> CollectTallyKeys(Dictionary<TallyKey, Cell> tally)
        {
            var keys = tally.Keys
                .OrderBy(x => x.IsfId)
                .ThenBy(x => x.IsfLevel1Id)
                .ThenBy(x => x.IsfLevel2Id)
                .ThenBy(x => x.QuestionPoolId);
            return keys.ToList();
        }

        private async Task RunTally()
        {
            var responses = await dbContext.InterviewResponse
                .Include(ir => ir.InterviewAnswers)
                    .ThenInclude(ia => ia.InterviewElement)
                        .ThenInclude(ie => ie.QuestionPool)
                .Include(ir => ir.InterviewAnswers)
                    .ThenInclude(ia => ia.InterviewElement)
                        .ThenInclude(ie => ie.Isf)
                .Include(ir => ir.InterviewAnswers)
                    .ThenInclude(ia => ia.InterviewElement)
                        .ThenInclude(ie => ie.IsfLevel1)
                .Include(ir => ir.InterviewAnswers)
                    .ThenInclude(ia => ia.InterviewElement)
                        .ThenInclude(ie => ie.IsfLevel2)
                .Where(ir => ir.Interview.OwnerAssessment.Id == activityId)
                .ToListAsync();

            foreach (var response in responses)
            {
                if (response.InterviewAnswers == null) continue;

                foreach (var answer in response.InterviewAnswers)
                {
                    if (!QuestionTypes.IsInterviewProper(answer.InterviewElement.QuestionPool.Category)) continue;
                    Tally(answer, tallySummary, TallyKey.TallyType.ForSummary);
                    Tally(answer, tallyDetail, TallyKey.TallyType.ForDetail);
                }
            }
        }

        private static void Tally(
            InterviewResponseElement answer, 
            Dictionary<TallyKey, Cell> tally, 
            TallyKey.TallyType tallyType)
        {
            TallyKey tk = new(answer.InterviewElement, tallyType);
            if (!tally.TryGetValue(tk, out Cell cell))
            {
                cell = new Cell();
                tally.Add(tk, cell);
            }
            cell.Tally(answer);
        }
    }
}
