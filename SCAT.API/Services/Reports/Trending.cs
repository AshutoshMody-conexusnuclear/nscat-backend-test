using Microsoft.EntityFrameworkCore;

using SCAT.API.Repositories;
using SCAT.API.Services.Reports.TrendingReport;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Data;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;

using RT = SCAT.API.Services.Reports.ReportTools;

namespace SCAT.API.Services.Reports.TrendingReport
{
    public class Report
    {
        public List<ReportHeading> Headings { get; private set; }
        public List<ReportRow> Rows { get; private set; }

        public Report(HashSet<TallyKey> tallyKeys, ReportColumns columns)
        {
            MakeHeadings(columns);
            var isfSummary = tallyKeys.OrderBy(x => x.IsfId).ThenBy(x => x.IsfLevel1Id).ThenBy(x => x.IsfLevel2Id).ToList();
            MakeRows(isfSummary, columns);
        }

        private void MakeHeadings(ReportColumns columns)
        {
            Headings = new();
            foreach (var item in columns.InterviewSummary)
            {
                Headings.Add(new ReportHeading(ReportHeading.HeadingType.Interview, item));
            }
            foreach (var item in columns.SurveySummary)
            {
                Headings.Add(new ReportHeading(ReportHeading.HeadingType.Survey, item));
            }
        }

        private void MakeRows(List<TallyKey> isfSummary, ReportColumns columns)
        {
            Rows = new();

            foreach(var isfDescription in isfSummary)
            {
                ReportRow row = new(isfDescription);

                foreach(var heading in Headings)
                {
                    ReportColumns.ActivityInstance column = null;
                    switch (heading.SourceType)
                    {
                        case ReportHeading.HeadingType.Interview:
                            column = columns.InterviewSummary.Where(x => x.ActivityId == heading.ActivityId).FirstOrDefault();
                            break;
                        case ReportHeading.HeadingType.Survey:
                            column = columns.SurveySummary.Where(x => x.ActivityId == heading.ActivityId).FirstOrDefault();
                            break;
                    }

                    if (column != null)
                    {
                        var item = column.IsfScores.Where(x => x.Level1Id == isfDescription.IsfLevel1Id && x.Level2Id == isfDescription.IsfLevel2Id).FirstOrDefault();
                        if (item != null)
                        {
                            row.AddScore(RT.CalculatedValueFormat(item.Score, 0));
                        }
                        else
                        {
                            row.AddScore("NR");
                        }
                    }
                    else
                    {
                        row.AddScore("NR");
                    }
                }

                Rows.Add(row);
            }
        }

        public class ReportHeading
        {
            public enum HeadingType {
                Interview = 1,
                Survey
            }

            public int ActivityId { get; }
            public string ActivityTitle { get; }
            public DateTime ActivityDate { get; }
            public HeadingType SourceType { get; }
            public string SourceTypeName { get; }

            public ReportHeading(HeadingType source, ReportColumns.ActivityInstance activity)
            {
                SourceType = source;
                SourceTypeName = source == HeadingType.Interview ? "Interview" : "Survey";
                ActivityId = activity.ActivityId;
                ActivityTitle = activity.ActivityTitle;
                ActivityDate = activity.ActivityDate;
            }
        }

        public class ReportRow
        {
            public TallyKey IsfDescription { get; }
            public List<string> Scores { get; }
            public ReportRow(TallyKey isfDescription)
            {
                IsfDescription = isfDescription;
                Scores = new();
            }

            public void AddScore(string score)
            {
                Scores.Add(score);
            }
        }
    }

    public class ReportColumns
    {
        public List<ActivityInstance> InterviewSummary { get; }
        public List<ActivityInstance> SurveySummary { get; }

        public ReportColumns()
        {
            InterviewSummary = new();
            SurveySummary = new();
        }

        public class ActivityInstance
        {
            public ActivityInstance(int activityId, string title, DateTime date)
            {
                ActivityId = activityId;
                ActivityTitle = title;
                ActivityDate = date.Date;
                IsfScores = new();
            }
            public int ActivityId { get; }
            public string ActivityTitle { get; }
            public DateTime ActivityDate { get; }
            public List<IsfScore> IsfScores { get; }
        }

        public class IsfScore
        {
            public IsfScore(TallyKey tk, Cell cell)
            {

                Level1Id = tk.IsfLevel1Id;
                Level1LongName = tk.Level1LongName;
                Level1ShortName = tk.Level1ShortName;
                Level2LongName = tk.Level2LongName;
                Level2ShortName = tk.Level2ShortName;
                Level2Id = tk.IsfLevel2Id;
                Score = cell.PositivePcent;
            }

            public int Level1Id { get;}
            public string Level1LongName { get; }
            public string Level1ShortName { get; }
            public int Level2Id { get; }
            public string Level2LongName { get; }
            public string Level2ShortName { get; }
            public double Score { get; }
        }
    }

    public class TallyKey
    {
        public int IsfId { get; }
        public string IsfName { get; }
        public int IsfLevel1Id { get; }
        public string Level1LongName { get; }
        public string Level1ShortName { get; }
        public int IsfLevel2Id { get; }
        public string Level2LongName { get; }
        public string Level2ShortName { get; }
        public int Hash { get; }
        
        public TallyKey(Isf isf, IsfLevel1 isfLevel1, IsfLevel2 isfLevel2)
        {
            IsfId = isf.Id;
            IsfName = MappingProfile.IsfName(isf);

            IsfLevel1Id = isfLevel1.Id;
            Level1LongName = MappingProfile.IsfLevel1LongName(isfLevel1);
            Level1ShortName = MappingProfile.IsfLevel1ShortName(isfLevel1);
            if (isfLevel2 != null)
            {
                IsfLevel2Id = isfLevel2.Id;
                Level2LongName = MappingProfile.IsfLevel2LongName(isfLevel2);
                Level2ShortName = MappingProfile.IsfLevel2ShortName(isfLevel2);
            }

            Hash = Tuple
                .Create(IsfLevel1Id, IsfLevel2Id)
                .GetHashCode();
        }

        public class EqualityComparer : IEqualityComparer<TallyKey>
        {
            public bool Equals(TallyKey x, TallyKey y)
            {
                return x.IsfLevel1Id == y.IsfLevel1Id
                    && x.IsfLevel2Id == y.IsfLevel2Id;
            }

            public int GetHashCode([DisallowNull] TallyKey obj)
            {
                return obj.Hash;
            }
        }
    }

    public class Cell
    {
        public int PositiveCount { get; private set; }
        public int ResponseCount { get; private set; }

        public double PositivePcent 
        {
            get
            {
                return ResponseCount > 0 ? (double)PositiveCount / (double)ResponseCount * 100: 0;
            }
        }

        public void Tally(InterviewResponseElement ire)
        {
            if (ire.Rating != null)
            {
                ++ResponseCount;
                if (ire.Rating > ActivityConstants.ThreePointScale.Neutral)
                {
                    ++PositiveCount;
                }
            }
        }

        public void Tally(SurveyResponseElement sre)
        {
            if (sre.ResponseValue != 0)
            {
                ++ResponseCount;
                if (sre.ResponseValue >= 5)
                {
                    ++PositiveCount;
                }
            }
        }
    }
}

namespace SCAT.API.Services.Reports
{
    public class Trending
    {
        private readonly ScatDbContext dbContext;
        private readonly ReportColumns reportColumns;
        private readonly HashSet<TallyKey> allTallyKeys;
        private Report report;

        public Trending(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
            reportColumns = new();
            allTallyKeys = new(new TallyKey.EqualityComparer());
        }

        public Report Results()
        {
            return report;
        }

        public async Task RunReport(string userEmail, bool isUtilityAdmin, int[] activityIds)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);
            foreach (var activityId in activityIds)
            {
                await RunSingleActivityReport(user, isUtilityAdmin, activityId);
            }
            report = new Report(allTallyKeys, reportColumns);
        }

        private async Task RunSingleActivityReport(UserAccount user, bool isUtilityAdmin, int activityId)
        {
            var activity = await ActivityRepo.FindActivity(activityId, user, isUtilityAdmin, dbContext);
            if (activity == null)
            {
                ScatException.Throw("No such activity or access denied", ScatException.ErrorCode.BadRequest);
            }
            reportColumns.InterviewSummary.Add(await MakeInterviewSummary(activity));
            reportColumns.SurveySummary.Add(await MakeSurveySummary(activity));
        }

        private async Task<ReportColumns.ActivityInstance> MakeInterviewSummary(Assessment activity)
        {
            Dictionary<TallyKey, Cell> tally = new(new TallyKey.EqualityComparer());

            var interviews = await dbContext.Interview
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.QuestionPool)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.Isf)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel1)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel2)
                .Where(i => i.OwnerAssessment.Id == activity.Id)
                .ToListAsync();

            foreach (var interview in interviews)
            {
                var responses = await dbContext.InterviewResponse
                    .Include(ire => ire.InterviewAnswers)
                    .Where(ir => ir.InterviewId == interview.Id)
                    .ToListAsync();

                foreach (var response in responses)
                {
                    if (response.InterviewAnswers == null) continue;

                    foreach (var ire in response.InterviewAnswers)
                    {
                        if (ire.Rating == null) continue;

                        var question = interview.InterviewElement
                            .Where(ie => ie.Id == ire.InterviewElementId)
                            .FirstOrDefault();
                        if (question != null)
                        {
                            if (!QuestionTypes.IsInterviewProper(question.QuestionPool.Category)) continue;
                            TallyKey tk = new(question.Isf, question.IsfLevel1, question.IsfLevel2);
                            if (!tally.TryGetValue(tk, out Cell cell))
                            {
                                cell = new Cell();
                                tally.Add(tk, cell);
                            }
                            cell.Tally(ire);
                        }
                    }
                }
            }

            return CreateColumn(activity.Id, activity.Title, activity.StartDate, tally);
        }

        private async Task<ReportColumns.ActivityInstance> MakeSurveySummary(Assessment activity)
        {
            Dictionary<TallyKey, Cell> tally = new(new TallyKey.EqualityComparer());

            var survey = await dbContext.Survey
                .Include(s => s.OwnerAssessment)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.QuestionPool)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.Isf)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.IsfLevel1)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.IsfLevel2)
                .Where(s => s.OwnerAssessment.Id == activity.Id)
                .FirstOrDefaultAsync();

            if (survey != null)
            {
                var responseIds = dbContext.SurveyResponse
                    .Where(r => r.SurveyId == survey.Id)
                    .Select(r => r.Id)
                    .ToList();

                foreach (var responseId in responseIds)
                {
                    var response = await dbContext.SurveyResponse
                        .Include(r => r.SurveyAnswers)
                        .Where(r => r.Id == responseId)
                        .FirstOrDefaultAsync();

                    if (response == null) continue;

                    foreach (var sre in response.SurveyAnswers)
                    {
                        if (sre.ResponseValue == 0) continue;

                        var question = survey.SurveyElement
                            .Where(se => se.Id == sre.SurveyElementId)
                            .FirstOrDefault();
                        if (question != null)
                        {
                            if (!QuestionTypes.IsSurveyProper(question.QuestionPool.Category)) continue;
                            TallyKey tk = new(question.Isf, question.IsfLevel1, question.IsfLevel2);
                            if (!tally.TryGetValue(tk, out Cell cell))
                            {
                                cell = new Cell();
                                tally.Add(tk, cell);
                            }
                            cell.Tally(sre);
                        }
                    }
                }
            }
            return CreateColumn(activity.Id, activity.Title, activity.StartDate, tally);
        }

        private ReportColumns.ActivityInstance CreateColumn(int activityId, string title, DateTime date, Dictionary<TallyKey, Cell> tally)
        {
            ReportColumns.ActivityInstance column = new(activityId, title, date.Date);

            foreach (var tk in tally.Keys.OrderBy(x => x.IsfId).ThenBy(x => x.IsfLevel1Id).ThenBy(x => x.IsfLevel2Id))
            {
                column.IsfScores.Add(new ReportColumns.IsfScore(tk, tally[tk]));
                allTallyKeys.Add(tk);
            }
            return column;
        }
    }
}
