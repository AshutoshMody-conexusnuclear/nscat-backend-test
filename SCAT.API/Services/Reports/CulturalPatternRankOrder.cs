using Microsoft.EntityFrameworkCore;

using SCAT.API.Services.Reports.CPRO;
using SCAT.Data;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using RT = SCAT.API.Services.Reports.ReportTools;


namespace SCAT.API.Services.Reports.CPRO
{
    public class AnswerProjection
    {
        public int SurveyId { get; set; }
        public string QuestionText { get; set; }
        public int QuestionId { get; set; }
        public int ResponseValue { get; set; }
    }

    public class SurveyProjection
    {
        public string ActivityTitle { get; set; }
        public string SurveyTitle { get; set; }
        public DateTime ActivityDate { get; set; }
        public int SurveyId { get; set; }
        public string UtilityShortName { get; set; }
    }

    public class TallyKey
    {
        public int SurveyId { get; private set; }
        public string UtilityShortName { get; private set; }
        public int QuestionId { get; private set; }
        public string QuestionText { get; private set; }
        public int Hash { get; private set; }

        public string ActivityTitle { get; private set; }
        public string SurveyTitle { get; private set; }
        public DateTime ActivityDate { get; private set; }

        public TallyKey(AnswerProjection answer, SurveyProjection survey)
        {
            SurveyId = answer.SurveyId;
            SurveyTitle = survey.SurveyTitle;
            QuestionId = answer.QuestionId;
            QuestionText = answer.QuestionText;
            ActivityTitle = survey.ActivityTitle;
            ActivityDate = survey.ActivityDate;
            UtilityShortName = survey.UtilityShortName;

            Hash = Tuple
                .Create(SurveyId, QuestionId)
                .GetHashCode();
        }

        public class EqualityComparer : IEqualityComparer<TallyKey>
        {
            public bool Equals(TallyKey x, TallyKey y)
            {
                return x.SurveyId == y.SurveyId
                    && x.QuestionId == y.QuestionId;
            }

            public int GetHashCode([DisallowNull] TallyKey obj)
            {
                return obj.Hash;
            }
        }
    }

    class Cell
    {
        public int ResponseSum { get; private set; }
        public int ResponseCount { get; private set; }
        public double ResponseAverage { get; private set; }

        public Cell()
        {
            ResponseSum = 0;                
            ResponseCount = 0;
            ResponseAverage = 0;
        }

        public void CalculateAverage()
        {
            if (ResponseCount > 0)
            {
                ResponseAverage = (double)ResponseSum / (double)ResponseCount;
            }
        }

        public void Tally(AnswerProjection answer)
        {
            if (answer.ResponseValue != 0)
            {
                ++ResponseCount;
                ResponseSum += answer.ResponseValue;
            }
        }
    }

    public class Report
    {
        public int RowCount { get; private set; }
        public int ColumnCount { get; private set; }
        public List<SurveyReport> SurveyReports { get; private set; }

        public Report()
        {
            SurveyReports = new();
        }
        public void PrepareForPresentation()
        {
            ColumnCount = SurveyReports.Count;
            SurveyReports = SurveyReports.OrderBy(x => x.ActivityDate).ThenBy(x => x.UtilityShortName).ToList();

            RowCount = 0;
            foreach (var survey in SurveyReports)
            {
                survey.RankOrderQuestions();
                RowCount = Math.Max(RowCount, survey.Questions.Count);
            }
        }

        public class SurveyReport
        {
            public string UtilityShortName { get; private set; }
            public string ActivityTitle { get; private set; }
            public string SurveyTitle { get; private set; }
            public DateTime ActivityDate { get; private set; }
            public List<Question> Questions { get; private set; }

            public  void RankOrderQuestions()
            {
                Questions = Questions.OrderByDescending(x => x.Score).ToList();
            }

            public SurveyReport(TallyKey tk)
            {
                UtilityShortName = tk.UtilityShortName;
                SurveyTitle = tk.SurveyTitle;
                ActivityTitle = tk.ActivityTitle;
                ActivityDate = tk.ActivityDate;

                Questions = new();
            }

            public class Question
            {
                public Question(string text, double score)
                {
                    Text = text;
                    Score = score;
                }

                public string Text { get; private set; }
                public double Score;
            }
        }
    }
}

namespace SCAT.API.Services.Reports
{
    public class CulturalPatternRankOrder
    {
        private readonly ScatDbContext dbContext;
        private Dictionary<TallyKey, Cell> tally;
        private Report report;

        public CulturalPatternRankOrder(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task RunReport(DateTime startDateRange, DateTime endDateRange, string[] utilitiesShortName)
        {
            List<string> utilities = utilitiesShortName.Where(x => !string.IsNullOrEmpty(x.Trim())).ToList();

            var surveys = await dbContext.Survey
                .Include(s => s.OwnerAssessment)
                    .ThenInclude(asmt => asmt.OwnerUtility)
                .Where(s => 
                    s.OwnerAssessment.StartDate.Date >= startDateRange.Date
                    && s.OwnerAssessment.StartDate.Date <= endDateRange.Date
                    && utilities.Any(sn  => sn == s.OwnerAssessment.OwnerUtility.ShortName))
                .Select(s => new SurveyProjection()
                {
                    ActivityDate = s.OwnerAssessment.StartDate.Date,
                    ActivityTitle = s.OwnerAssessment.Title,
                    SurveyId = s.Id,
                    SurveyTitle = s.Title,
                    UtilityShortName = s.OwnerAssessment.OwnerUtility.ShortName
                })
                .ToListAsync();

            var surveyIds = surveys.Select(s => s.SurveyId).ToList();

            var answers = await dbContext.SurveyResponseElement
                .Include(sre => sre.SurveyElement)
                    .ThenInclude(se => se.QuestionPool)
                .Where(sre =>
                    sre.SurveyElement.QuestionPool.Category == Domain.QuestionType.CulturalPattern                   
                    && surveyIds.Any(x => x == sre.SurveyElement.SurveyId))
                .OrderBy(sre => sre.SurveyElement.SurveyId)
                .Select(sre => new AnswerProjection()
                {
                    SurveyId = sre.SurveyElement.SurveyId,
                    QuestionText = sre.SurveyElement.QuestionPool.QuestionText,
                    QuestionId = sre.SurveyElement.QuestionPool.Id,
                    ResponseValue = sre.ResponseValue,
                })
                .ToListAsync();

            tally = new( new TallyKey.EqualityComparer());
            RunTally(surveys, answers);
            RunCalculations();
            MakeReport();
        }

        public Report Results()
        {
            return report;
        }

        public MemoryStream CsvResults()
        {
            MemoryStream memoryStream = new();
            StreamWriter csv = new(memoryStream);

            csv.WriteLine(
                $"{RT.QQ("Activity Date")}," +
                $"{RT.QQ("Utility")}," +
                $"{RT.QQ("Activity Title")}," +
                $"{RT.QQ("Survey Title")}," +
                $"{RT.QQ("Cultural Pattern Questions ranked high score (left-most) to low score")},");

            foreach(var surveyReport in report.SurveyReports)
            {
                csv.Write(
                    $"{RT.QQ(surveyReport.ActivityDate.ToString("yyyy-MMM-dd"))}," +
                    $"{RT.QQ(surveyReport.UtilityShortName)}," +
                    $"{RT.QQ(surveyReport.ActivityTitle)}," +
                    $"{RT.QQ(surveyReport.SurveyTitle)},");

                foreach (var question in surveyReport.Questions)
                {
                    csv.Write($"{RT.QQ(question.Text)},");
                }
                csv.WriteLine();
            }

            csv.Flush();
            return memoryStream;
        }

        private void RunTally(List<SurveyProjection> surveys, List<AnswerProjection> answers)
        {
            foreach (var answer in answers)
            {
                TallyKey tk = new(answer, 
                    surveys.Where(s => s.SurveyId == answer.SurveyId)
                    .FirstOrDefault());
                if (!tally.TryGetValue(tk, out Cell cell))
                {
                    cell = new Cell();
                    tally.Add(tk, cell);
                }
                cell.Tally(answer);
            }
        }

        private void RunCalculations()
        {
            foreach(var cell in tally.Values)
            {
                cell.CalculateAverage();
            }
        }

        private void MakeReport()
        {
            report = new Report();
            Report.SurveyReport surveyReport = null;

            var tallyKeys = tally.Keys.OrderBy(x => x.SurveyId).ToList();

            int lastSurveyId = 0;
            foreach (var tk in tallyKeys)
            {
                Cell cell = tally[tk];
                if (tk.SurveyId != lastSurveyId)
                {
                    lastSurveyId = tk.SurveyId;
                    surveyReport = new(tk);
                    report.SurveyReports.Add(surveyReport);
                }
                surveyReport.Questions.Add(new Report.SurveyReport.Question(tk.QuestionText, cell.ResponseAverage));
            }

            report.PrepareForPresentation();
        }
    }
}
