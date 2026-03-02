#undef IncludeSurveyInTopTenTallies
using Microsoft.EntityFrameworkCore;

using SCAT.API.Repositories;
using SCAT.API.Services.Reports.SICR;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Data;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;

using RT = SCAT.API.Services.Reports.ReportTools;


namespace SCAT.API.Services.Reports.SICR
{
    public enum DataSource
    {
        Unspecified = 0,
        Survey,
        Interview
    }

    public class Report
    {
        public string ActivityTitle { get; }
        public string NegativeText { get; }
        public string NeutralText { get; }
        public string PositiveText { get; }
        public List<IsfReportItem> MostPositiveByIsf { get; }
        public List<IsfReportItem> MostNegativeByIsf { get; }
        public List<ThemeTallyCell> ThemeTallies { get; }
        public List<ReportPage> Pages { get; }

        private static readonly int MostExtremeCount = 10;

        public Report(
            Assessment activity,
            HashSet<Tuple<IsfLevel1, IsfLevel2>> isfs,
            Dictionary<TallyKey, TallyCell> overallTallies, 
            Dictionary<TallyKey, TallyCell> demographicTallies,
            Dictionary<TallyKey, TallyCell> isfTallies,
            Dictionary<string, ThemeTallyCell>.ValueCollection themeTallies)
        {
            ActivityTitle = activity.Title;
            NegativeText = activity.RatingNegativeLabel;
            NeutralText = activity.RatingNeutralLabel;
            PositiveText = activity.RatingPositiveLabel;
            ThemeTallies = themeTallies.OrderBy(x => x.ThemeText).ToList();

            Pages = new();

            List<IsfReportItem> isfReportItems = MakeIsfReportItems(isfTallies);
            MostPositiveByIsf = isfReportItems.OrderByDescending(x => x.Tallies.PositivePcent)
                .ThenByDescending(x => x.Tallies.ResponseCount)
                .Take(MostExtremeCount)
                .ToList();
            MostNegativeByIsf = isfReportItems.OrderByDescending(x => x.Tallies.NegativePcent)
                .ThenByDescending(x => x.Tallies.ResponseCount)
                .Take(MostExtremeCount)
                .ToList();

            foreach (var isf in isfs.OrderBy(x => RT.ValueOrDefault(x.Item1)).ThenBy(x => RT.ValueOrDefault(x.Item2)))
            {
                ReportPage page = MakeOverallComparisons(overallTallies, isf);
                Pages.Add(page);

                MakeDemographicComparisons(demographicTallies, isf, page);
            }
        }

        private static void MakeDemographicComparisons(Dictionary<TallyKey, TallyCell> demographicTallies, Tuple<IsfLevel1, IsfLevel2> isf, ReportPage destinationPage)
        {
            var keys = demographicTallies.Keys
                .Where(x => x.IsfLevel1 == RT.ValueOrDefault(isf.Item1) && x.IsfLevel2 == RT.ValueOrDefault(isf.Item2))
                .OrderBy(x => x.QuestionType).ThenBy(x => x.ChoiceText).ThenBy(x => x.Source);

            var demographicHeaders = keys.Select(x => new DemographicHeader(x.QuestionType, x.ChoiceText))
                .OrderBy(x => x.QuestionType)
                .ThenBy(x => x.ChoiceText)
                .Distinct()
                .ToList();

            DemographicComparison dc = null;
            QuestionType lastQuestionType = 0;
            foreach (var header in demographicHeaders)
            {
                if (dc == null || header.QuestionType != lastQuestionType)
                {
                    dc = new(header.QuestionType);
                    destinationPage.DemographicComparisons.Add(dc);
                }
                lastQuestionType = header.QuestionType;


                var demoSpecificKeys = keys.Where(x => x.QuestionType == header.QuestionType && x.ChoiceText == header.ChoiceText).ToList();

                TallyCell surveyItem = null;
                TallyCell interviewItem = null;
                foreach (var tallyKey in demoSpecificKeys)
                {
                    var item = demographicTallies[tallyKey];
                    switch (tallyKey.Source)
                    {
                        case DataSource.Survey:
                            surveyItem = item;
                            break;
                        case DataSource.Interview:
                            interviewItem = item;
                            break;
                    }
                }
                var demoChoiceComparison = new DemographicComparison.DemographicChoice(header.ChoiceText, surveyItem, interviewItem);
                dc.DemographicChoices.Add(demoChoiceComparison);
            }
        }

        private static ReportPage MakeOverallComparisons(Dictionary<TallyKey, TallyCell> overallTallies, Tuple<IsfLevel1, IsfLevel2> isf)
        {
            var keys = overallTallies.Keys.Where(x => x.IsfLevel1 == RT.ValueOrDefault(isf.Item1) && x.IsfLevel2 == RT.ValueOrDefault(isf.Item2));
            OverallReportItem overallSurvey = null;
            OverallReportItem overallInterview = null;
            foreach (var tallyKey in keys)
            {
                TallyCell tallyCell = overallTallies[tallyKey];
                OverallReportItem overallItem = new(tallyKey, tallyCell);

                switch (tallyKey.Source)
                {
                    case DataSource.Survey:
                        overallSurvey = overallItem;
                        break;
                    case DataSource.Interview:
                        overallInterview = overallItem;
                        break;
                }
            }

            ReportPage page = new(isf.Item1, isf.Item2, overallSurvey, overallInterview);
            return page;
        }

        private static List<IsfReportItem> MakeIsfReportItems(Dictionary<TallyKey, TallyCell> isfTallies)
        {
            List<IsfReportItem> result = new();
            foreach (var tallyKey in isfTallies.Keys)
            {
                TallyCell tallyCell = isfTallies[tallyKey];
                result.Add(new(tallyKey, tallyCell));
            }
            return result;
        }
    }

    class DemographicHeader : IEquatable<DemographicHeader>
    {
        public QuestionType QuestionType { get; }
        public string ChoiceText { get; }

        public DemographicHeader(QuestionType questionType, string choiceText)
        {
            QuestionType = questionType;
            ChoiceText = choiceText;
        }

        public bool Equals(DemographicHeader other)
        {
            return QuestionType == other.QuestionType && ChoiceText == other.ChoiceText;
        }
        public override bool Equals(object obj)
            => obj is DemographicHeader demographicHeader && Equals(demographicHeader);

        public override int GetHashCode()
        {
            return QuestionType.GetHashCode() ^ ChoiceText.GetHashCode();
        }
    }

    public class ReportPage
    {
        public int IsfLevel1Id { get; }
        public string IsfLevel1LongName { get; }
        public string IsfLevel1ShortName { get; }
        public int IsfLevel2Id { get; }
        public string IsfLevel2LongName { get; }
        public string IsfLevel2ShortName { get; }
        public OverallReportItem OverallSurvey { get; }
        public OverallReportItem OverallInterview { get; }

        public List<DemographicComparison> DemographicComparisons { get; }

        public ReportPage(IsfLevel1 isfLevel1, IsfLevel2 isfLevel2, 
            OverallReportItem overallSurvey, OverallReportItem overallInterview)
        {
            IsfLevel1Id = isfLevel1.Id;
            IsfLevel1LongName = isfLevel1.LongName;
            IsfLevel1ShortName = isfLevel1.ShortName;

            if (isfLevel2 != null)
            {
                IsfLevel2Id = isfLevel2.Id;
                IsfLevel2LongName = isfLevel2.LongName;
                IsfLevel2ShortName = isfLevel2.ShortName;
            }
            else
            {
                IsfLevel2Id = 0;
                IsfLevel2LongName = string.Empty;
                IsfLevel2ShortName = string.Empty;
            }

            OverallSurvey = overallSurvey;
            OverallInterview = overallInterview;

            DemographicComparisons = new();
        }
    }

    public class OverallReportItem
    {
        public DataSource Source { get; }
        public string SourceName { get; }
        public TallyCell Tallies { get; }

        public OverallReportItem(TallyKey key, TallyCell cell)
        {
            Source = key.Source;
            SourceName = key.SourceName;
            Tallies = cell;
        }
    }

    public class IsfReportItem
    {
        public TallyKey TallyKey { get; }
        public TallyCell Tallies { get; }

        public IsfReportItem(TallyKey key, TallyCell cell)
        {
            TallyKey = key;
            Tallies = cell;
        }
    }

    public class DemographicComparison
    {
        public QuestionType QuestionType { get; }
        public string QuestionTypeName { get; }
        public List<DemographicChoice> DemographicChoices { get; }

        public DemographicComparison(QuestionType questionType)
        {
            QuestionType = questionType;
            QuestionTypeName = MappingProfile.EnumToString(QuestionType);
            DemographicChoices = new();
        }

        public class DemographicChoice
        {
            public string DemographicChoiceText { get; }
            public TallyCell SurveyTally { get; }
            public TallyCell InterviewTally { get; }

            public DemographicChoice(string choiceText, TallyCell surveyTally, TallyCell interviewTally)
            {
                DemographicChoiceText = choiceText;
                SurveyTally = surveyTally;
                InterviewTally = interviewTally;
            }
        }
    }

    public class TallyCell
    {
        public int PositiveCount { get; private set; }
        public int NeutralCount { get; private set; }
        public int NegativeCount { get; private set; }
        public int ResponseCount { get; private set; }
        private int scoreSum;

        public double PositivePcent
        {
            get
            {
                return ResponseCount > 0 ? (double)PositiveCount / (double)ResponseCount * 100 : 0;
            }
        }
        public double NeutralPcent
        {
            get
            {
                return ResponseCount > 0 ? (double)NeutralCount / (double)ResponseCount * 100 : 0;
            }
        }
        public double NegativePcent
        {
            get
            {
                return ResponseCount > 0 ? (double)NegativeCount / (double)ResponseCount * 100 : 0;
            }
        }

        public double AverageScore
        {
            get
            {
                return ResponseCount > 0 ? (double)scoreSum / (double)ResponseCount : 0;
            }
        }

        public void Tally(InterviewResponseElement ire)
        {
            if (ire.Rating != null)
            {
                ++ResponseCount;
                switch(ire.Rating)
                {
                    case ActivityConstants.ThreePointScale.Positive:
                        ++PositiveCount;
                        scoreSum += 3;
                        break;
                    case ActivityConstants.ThreePointScale.Neutral:
                        ++NeutralCount;
                        scoreSum += 2;
                        break;
                    case ActivityConstants.ThreePointScale.Negative:
                        ++NegativeCount;
                        scoreSum += 1;
                        break;
                }
            }
        }

        public void Tally(SurveyResponseElement sre)
        {
            if (sre.ResponseValue != 0)
            {
                ++ResponseCount;
                if (sre.ResponseValue <= 3)
                {
                    ++NegativeCount;
                }
                else if (sre.ResponseValue == 4)
                {
                    ++NeutralCount;
                }
                else if (sre.ResponseValue >= 5)
                {
                    ++PositiveCount;
                }
                scoreSum += sre.ResponseValue;
            }
        }
    }

    public class ThemeTallyCell
    {
        public string ThemeText { get; }
        public int SurveyCount { get; private set; }
        public int InterviewCount { get; private set; }

        public ThemeTallyCell(string themeText)
        {
            ThemeText = themeText;
        }

        public void Tally(DataSource datasource)
        {
            switch(datasource)
            {
                case DataSource.Interview:
                    ++InterviewCount;
                    break;
                case DataSource.Survey:
                    ++SurveyCount;
                    break;
            }
        }
    }

    public class TallyKey
    {
        public DataSource Source { get; }
        public string SourceName { get; }
        public int QuestionPoolId { get; }
        public int ChoiceValue { get; }
        public QuestionType QuestionType { get; private set; }
        public string ChoiceText { get; private set; }
        public int IsfLevel1 { get; }
        public string IsfLevel1LongName { get; private set;}
        public string IsfLevel1ShortName { get; private set; }
        public int IsfLevel2 { get; }
        public string IsfLevel2LongName { get; private set;}
        public string IsfLevel2ShortName { get; private set; }
        public HashSet<string> CoveredQuestions { get; }
        public int Hash { get; }

        public TallyKey(DataSource dataSource, int questionPoolId, int choiceValue, int isfLevel1, int isfLevel2)
        {
            Source = dataSource;
            SourceName = Source switch
            {
                DataSource.Survey => "Survey",
                DataSource.Interview => "Interview",
                _ => "Unspecified"
            };
            QuestionPoolId = questionPoolId;
            ChoiceValue = choiceValue;
            IsfLevel1 = isfLevel1;
            IsfLevel2 = isfLevel2;
            CoveredQuestions = new();
            Hash = Tuple.Create(dataSource, QuestionPoolId, ChoiceValue, IsfLevel1, IsfLevel2).GetHashCode();
        }

        public void SetUserData(QuestionType qt, string choiceText, IsfLevel1 isfLevel1, IsfLevel2 isfLevel2)
        {
            ChoiceText = choiceText;
            QuestionType = qt;
            IsfLevel1ShortName = MappingProfile.IsfLevel1ShortName(isfLevel1);
            IsfLevel1LongName = MappingProfile.IsfLevel1LongName(isfLevel1);
            IsfLevel2ShortName = MappingProfile.IsfLevel2ShortName(isfLevel2);
            IsfLevel2LongName = MappingProfile.IsfLevel2LongName(isfLevel2);
        }

        public class EqualityComparer : IEqualityComparer<TallyKey>
        {
            public bool Equals(TallyKey x, TallyKey y)
            {
                return x.QuestionPoolId == y.QuestionPoolId
                    && x.ChoiceValue == y.ChoiceValue
                    && x.Source == y.Source
                    && x.IsfLevel1 == y.IsfLevel1
                    && x.IsfLevel2 == y.IsfLevel2;
            }

            public int GetHashCode([DisallowNull] TallyKey obj)
            {
                return obj.Hash;
            }
        }
    }

    class IsfCollectionEqualityComparer : EqualityComparer<Tuple<IsfLevel1, IsfLevel2>>
    {
        public override bool Equals(Tuple<IsfLevel1, IsfLevel2> x, Tuple<IsfLevel1, IsfLevel2> y)
        {
            return RT.ValueOrDefault(x.Item1) == RT.ValueOrDefault(y.Item1)
                && RT.ValueOrDefault(x.Item2) == RT.ValueOrDefault(y.Item2);
        }

        public override int GetHashCode([DisallowNull] Tuple<IsfLevel1, IsfLevel2> obj)
        {
            return new Tuple<int, int>(RT.ValueOrDefault(obj.Item1), RT.ValueOrDefault(obj.Item2)).GetHashCode();
        }
    }
}

namespace SCAT.API.Services.Reports
{
    public class SurveyInterviewComparisons
    {
        private readonly ScatDbContext dbContext;
        private readonly Dictionary<TallyKey, TallyCell> demographicTallies = new(new TallyKey.EqualityComparer());
        private readonly Dictionary<TallyKey, TallyCell> overallTallies = new(new TallyKey.EqualityComparer());
        private readonly Dictionary<TallyKey, TallyCell> topTenTallies = new(new TallyKey.EqualityComparer());
        private readonly Dictionary<string, ThemeTallyCell> themeTallies = new();

        private Assessment activity;
        private Report report;

        public SurveyInterviewComparisons(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task RunReport(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            activity = await ActivityRepo.FindActivity(activityId, user, isUtilityAdmin, dbContext);
            if (activity == null)
            {
                ScatException.Throw("No such activity or access denied", ScatException.ErrorCode.BadRequest);
            }

            var survey = await dbContext.Survey
                .Include(s => s.OwnerAssessment)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.QuestionPool)
                        .ThenInclude(qp => qp.MultiChoiceAnswers)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.Isf)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.IsfLevel1)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.IsfLevel2)
                .Where(s => s.OwnerAssessment.Id == activity.Id)
                .FirstOrDefaultAsync();

            HashSet<Tuple<IsfLevel1, IsfLevel2>> allIsfs = MakeIsfHashSet();

            if (survey != null)
            {
                HashSet<Tuple<IsfLevel1, IsfLevel2>> surveyIsfs = CollectIsfsUsed(survey);
                allIsfs.UnionWith(surveyIsfs);

                CreateIsfTallyCells(DataSource.Survey, surveyIsfs, overallTallies);
                CreateDemographicTallyCells(survey, surveyIsfs);
#if IncludeSurveyInTopTenTallies
                CreateIsfTallyCells(DataSource.Unspecified, surveyIsfs, topTenTallies);
                CollectQuestions(survey, topTenTallies.Keys);
#endif

                var responseIds = dbContext.SurveyResponse
                    .Where(r => r.SurveyId == survey.Id)
                    .Select(r => r.Id)
                    .ToList();

                foreach (var responseId in responseIds)
                {
                    var surveyResponse = await dbContext.SurveyResponse
                        .Include(r => r.Comment)
                            .ThenInclude(c => c.ThemesLink)
                                .ThenInclude(tl => tl.Theme)
                        .Include(r => r.SurveyAnswers)
                            .ThenInclude(sre => sre.Comment)
                                .ThenInclude(tt => tt.ThemesLink)
                                    .ThenInclude(ttl => ttl.Theme)
                        .Where(r => r.Id == responseId)
                        .FirstOrDefaultAsync();
                    if (surveyResponse != null)
                    {
                        RunTally(survey, surveyResponse);
                        TallyThemes(surveyResponse);
                    }
                }
            }

            var interviews = await dbContext.Interview
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.QuestionPool)
                        .ThenInclude(qp => qp.MultiChoiceAnswers)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.Isf)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel1)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel2)
                .Where(i => i.OwnerAssessment.Id == activity.Id)
                .ToListAsync();

            if (interviews.Count > 0)
            {
                HashSet<Tuple<IsfLevel1, IsfLevel2>> interviewIsfs = CollectIsfsUsed(interviews);
                allIsfs.UnionWith(interviewIsfs);

                CreateIsfTallyCells(DataSource.Interview, interviewIsfs, overallTallies);
                CreateDemographicTallyCells(interviews, interviewIsfs);
                CreateIsfTallyCells(DataSource.Unspecified, interviewIsfs, topTenTallies);
                CollectQuestions(interviews, topTenTallies.Keys);

                foreach (var interview in interviews)
                {
                    var interviewResponses = await dbContext.InterviewResponse
                        .Include(ire => ire.InterviewAnswers)
                            .ThenInclude(ia => ia.Answer)
                                .ThenInclude(tt => tt.ThemesLink)
                                    .ThenInclude(ttl => ttl.Theme)
                        .Where(ir => ir.InterviewId == interview.Id)
                        .ToListAsync();
                    RunTally(interview, interviewResponses);
                    TallyThemes(interviewResponses);
                }
            }

            report = new(
                activity, 
                allIsfs, 
                overallTallies, 
                demographicTallies, 
                topTenTallies, 
                themeTallies.Values);
        }

        public Report Results()
        {
            return report;
        }

        private static HashSet<Tuple<IsfLevel1, IsfLevel2>> MakeIsfHashSet()
        {
            return new HashSet<Tuple<IsfLevel1, IsfLevel2>>(new IsfCollectionEqualityComparer());
        }

        private static HashSet<Tuple<IsfLevel1, IsfLevel2>> CollectIsfsUsed(Survey survey)
        {
            //Collect all the ISF's used in the survey.
            HashSet<Tuple<IsfLevel1, IsfLevel2>> isfCollection = MakeIsfHashSet();
            foreach (var element in survey.SurveyElement)
            {
                if (element.ElementType == SurveyElementType.TextBlock) continue;
                if (QuestionTypes.IsSurveyProper(element.QuestionPool.Category))
                {
                    var isf = new Tuple<IsfLevel1, IsfLevel2>(element.IsfLevel1, element.IsfLevel2);
                    isfCollection.Add(isf);
                }
            }
            return isfCollection;
        }

        private static HashSet<Tuple<IsfLevel1, IsfLevel2>> CollectIsfsUsed(List<Interview> interviews)
        {
            //Collect all the ISF's used in the interviews.
            HashSet<Tuple<IsfLevel1, IsfLevel2>> isfCollection = MakeIsfHashSet();

            foreach (var interview in interviews)
            {
                foreach (var element in interview.InterviewElement)
                {
                    if (QuestionTypes.IsInterviewProper(element.QuestionPool.Category))
                    {
                        var isf = new Tuple<IsfLevel1, IsfLevel2>(element.IsfLevel1, element.IsfLevel2);
                        isfCollection.Add(isf);
                    }
                }
            }
            return isfCollection;
        }

        private static List<Tuple<int, int>> CollectDemographicQandA(Survey survey, SurveyResponse response)
        {
            // Collected demographics are returned as tuples of question ID and response value
            List<Tuple<int, int>> demographicsForThisResponse = new();
            foreach (var sre in response.SurveyAnswers)
            {
                if (sre.ResponseValue == 0) continue;
                var question = survey.SurveyElement
                    .Where(se => se.Id == sre.SurveyElementId)
                    .FirstOrDefault();

                if (question != null
                    && IsWantedDemographic(question.QuestionPool.Category))
                {
                    demographicsForThisResponse.Add(new Tuple<int, int>(question.QuestionPool.Id, sre.ResponseValue));
                }
            }

            return demographicsForThisResponse;
        }

        private static List<Tuple<int, int>> CollectDemographicQandA(Interview interview, InterviewResponse response)
        {
            // Collected demographics are returned as tuples of question ID and response value
            List<Tuple<int, int>> demographicsForThisResponse = new();

            CollectDemographicQandA(interview, QuestionType.Demographic_Dept, response.Department, demographicsForThisResponse);
            CollectDemographicQandA(interview, QuestionType.Demographic_Level, response.Level, demographicsForThisResponse);
            CollectDemographicQandA(interview, QuestionType.Demographic_Site, response.Site, demographicsForThisResponse);
            CollectDemographicQandA(interview, QuestionType.Demographic_EmployeeType, response.EmployeeType, demographicsForThisResponse);

            return demographicsForThisResponse;
        }

#if IncludeSurveyInTopTenTallies
        private static void CollectQuestions(Survey survey, Dictionary<TallyKey, TallyCell>.KeyCollection tallyKeys)
        {
            foreach (var element in survey.SurveyElement)
            {
                if (element.ElementType == SurveyElementType.TextBlock
                    || element.QuestionPool == null
                    || string.IsNullOrEmpty(element.QuestionPool.QuestionText)
                    || element.IsfLevel1Id == null) continue;

                var tk = tallyKeys.Where(x => x.IsfLevel1 == (element.IsfLevel1Id??0) && x.IsfLevel2 == (element.IsfLevel2Id??0)).FirstOrDefault();
                if (tk != null)
                {
                    tk.CoveredQuestions.Add(element.QuestionPool.QuestionText);
                }
            }
        }
#endif

        private static void CollectQuestions(List<Interview> interviews, Dictionary<TallyKey, TallyCell>.KeyCollection tallyKeys)
        {
            foreach (var interview in interviews)
            {
                foreach (var element in interview.InterviewElement)
                {
                    if (element.QuestionPool == null
                        || string.IsNullOrEmpty(element.QuestionPool.QuestionText)
                        || element.IsfLevel1Id == null) continue;

                    var tk = tallyKeys.Where(x => x.IsfLevel1 == (element.IsfLevel1Id ?? 0) && x.IsfLevel2 == (element.IsfLevel2Id ?? 0)).FirstOrDefault();
                    if (tk != null)
                    {
                        tk.CoveredQuestions.Add(element.QuestionPool.QuestionText);
                    }
                }
            }
        }

        private static void CollectDemographicQandA(Interview interview, QuestionType category, string responseText, List<Tuple<int, int>> result)
        {
            InterviewElement question = interview.InterviewElement.FirstOrDefault(x => x.QuestionPool.Category == category);
            if (question != null)
            {
                var answer = question.QuestionPool.MultiChoiceAnswers.FirstOrDefault(x => x.ChoiceText == responseText);
                if (answer != null)
                {
                    result.Add(new Tuple<int, int>(question.QuestionPool.Id, answer.ChoiceValue));
                }
            }
        }

        private static void CreateIsfTallyCells(DataSource datasource, HashSet<Tuple<IsfLevel1, IsfLevel2>> isfsUsed, Dictionary<TallyKey, TallyCell> tallies)
        {
            /* The ISF's will be keys to 
             * cells accumulating overall results.
             */
            foreach (var isf in isfsUsed)
            {
                TallyKey tk = new(
                    datasource,
                    0,
                    0,
                    RT.ValueOrDefault(isf.Item1),
                    RT.ValueOrDefault(isf.Item2));
                if (!tallies.ContainsKey(tk))
                {
                    tk.SetUserData(
                        0,
                        string.Empty,
                        isf.Item1,
                        isf.Item2);
                    tallies.Add(tk, new TallyCell());
                }
            }
        }

        private void CreateDemographicTallyCells(Survey survey, HashSet<Tuple<IsfLevel1, IsfLevel2>> surveyIsfs)
        {
            /* The ISF's in conjunction with demographic choices will be keys to 
             * cells accumulating results.
             */
            
            /* Get the relevant demographic questions and 
             * make a tally cell for each demographic choice for each isf
             */
            foreach (var element in survey.SurveyElement)
            {
                if (element.ElementType == SurveyElementType.TextBlock) continue;
                CreateDemographicTallyCells(DataSource.Survey, element.QuestionPool, surveyIsfs);
            }
        }

        private void CreateDemographicTallyCells(List<Interview> interviews, HashSet<Tuple<IsfLevel1, IsfLevel2>> interviewIsfs)
        {
            /* The ISF's in conjunction with demographic choices will be keys to 
             * cells accumulating results.
             */

            /* Get the relevant demographic questions and 
             * make a tally cell for each demographic choice for each isf
             */

            foreach (var interview in interviews)
            {
                foreach (var element in interview.InterviewElement)
                {
                    CreateDemographicTallyCells(DataSource.Interview, element.QuestionPool, interviewIsfs);
                }
            }
        }

        private void CreateDemographicTallyCells(DataSource datasource, QuestionPool qp, HashSet<Tuple<IsfLevel1, IsfLevel2>> isfs)
        {
            if (IsWantedDemographic(qp.Category))
            {
                var choices = qp.MultiChoiceAnswers;
                foreach (var choice in choices)
                {
                    foreach (var isf in isfs)
                    {
                        TallyKey tk = new(
                            datasource,
                            qp.Id,
                            choice.ChoiceValue,
                            RT.ValueOrDefault(isf.Item1),
                            RT.ValueOrDefault(isf.Item2));
                        if (!demographicTallies.ContainsKey(tk))
                        {
                            tk.SetUserData(
                                qp.Category,
                                choice.ChoiceText,
                                isf.Item1,
                                isf.Item2);
                            demographicTallies.Add(tk, new TallyCell());
                        }
                    }
                }
            }
        }

        private void RunTally(Survey survey, SurveyResponse response)
        {
            if (response.SurveyAnswers == null) return;

            List<Tuple<int, int>> demographicsForThisResponse = CollectDemographicQandA(survey, response);

            // For each question, combine the isf with the demographics to make keys to update cells
            foreach (var sre in response.SurveyAnswers)
            {
                if (sre.ResponseValue == 0) continue;

                var question = survey.SurveyElement
                    .Where(se => se.Id == sre.SurveyElementId)
                    .FirstOrDefault();
                if (question != null
                    && QuestionTypes.IsSurveyProper(question.QuestionPool.Category))
                {
                    // Do overall by ISF and survey source
                    {
                        TallyKey tk = new(
                            DataSource.Survey,
                            0,
                            0,
                            question.IsfLevel1Id ?? 0,
                            question.IsfLevel2Id ?? 0);

                        if (overallTallies.ContainsKey(tk))
                        {
                            overallTallies[tk].Tally(sre);
                        }
                    }

#if IncludeSurveyInTopTenTallies
                    // Do overall by ISF
                    {
                        TallyKey tk = new(
                            DataSource.Unspecified,
                            0,
                            0,
                            question.IsfLevel1Id ?? 0,
                            question.IsfLevel2Id ?? 0);

                        if (topTenTallies.ContainsKey(tk))
                        {
                            topTenTallies[tk].Tally(sre);
                        }
                    }
#endif

                    // Do demographic breakdown
                    foreach (var demographic in demographicsForThisResponse)
                    {
                        TallyKey tk = new(
                            DataSource.Survey,
                            demographic.Item1,
                            demographic.Item2,
                            question.IsfLevel1Id ?? 0,
                            question.IsfLevel2Id ?? 0);
                        if (demographicTallies.ContainsKey(tk))
                        {
                            demographicTallies[tk].Tally(sre);
                        }
                    }
                }
            }
        }

        private void RunTally(Interview interview, List<InterviewResponse> responses)
        {
            // For each question, combine the isf with the demographics to make keys to update cells
            foreach (var response in responses)
            {
                if (response.InterviewAnswers == null) continue;

                List<Tuple<int, int>> demographicsForThisResponse = CollectDemographicQandA(interview, response);

                foreach (var ire in response.InterviewAnswers)
                {
                    if (ire.Rating == null) continue;

                    var question = interview.InterviewElement
                        .Where(ie => ie.Id == ire.InterviewElementId)
                        .FirstOrDefault();
                    if (question != null
                        && QuestionTypes.IsInterviewProper(question.QuestionPool.Category))
                    {
                        // Do overall by ISF and survey source
                        {
                            TallyKey tk = new(
                                DataSource.Interview,
                                0,
                                0,
                                question.IsfLevel1Id ?? 0,
                                question.IsfLevel2Id ?? 0);

                            if (overallTallies.ContainsKey(tk))
                            {
                                overallTallies[tk].Tally(ire);
                            }
                        }

                        // Do overall by ISF
                        {
                            TallyKey tk = new(
                                DataSource.Unspecified,
                                0,
                                0,
                                question.IsfLevel1Id ?? 0,
                                question.IsfLevel2Id ?? 0);

                            if (topTenTallies.ContainsKey(tk))
                            {
                                topTenTallies[tk].Tally(ire);
                            }
                        }

                        // Do demographic breakdown
                        foreach (var demographic in demographicsForThisResponse)
                        {
                            TallyKey tk = new(
                                DataSource.Interview,
                                demographic.Item1,
                                demographic.Item2,
                                question.IsfLevel1Id ?? 0,
                                question.IsfLevel2Id ?? 0);
                            if (demographicTallies.ContainsKey(tk))
                            {
                                demographicTallies[tk].Tally(ire);
                            }
                        }
                    }
                }
            }
        }
        
        private void TallyThemes(SurveyResponse response)
        {
            TallyThemes(DataSource.Survey, response.Comment);

            foreach(var sre in response.SurveyAnswers)
            {
                TallyThemes(DataSource.Survey, sre.Comment);
            }
        }

        private void TallyThemes(List<InterviewResponse> responses)
        {
            foreach (var response in responses)
            {
                foreach (var ire  in response.InterviewAnswers)
                {
                    TallyThemes(DataSource.Interview, ire.Answer);
                }
            }
        }

        private void TallyThemes(DataSource datasource, ThemeTaggable tt)
        {
            if (tt != null && tt.ThemesLink != null)
            {
                foreach (var ttl in tt.ThemesLink)
                {
                    if (ttl.Theme != null && !string.IsNullOrEmpty(ttl.Theme.Text))
                    {
                        if (!themeTallies.TryGetValue(ttl.Theme.Text, out ThemeTallyCell cell))
                        {
                            cell = new(ttl.Theme.Text);
                            themeTallies.Add(ttl.Theme.Text, cell);
                        }
                        cell.Tally(datasource);
                    }
                }
            }
        }

        private static bool IsWantedDemographic(QuestionType qt)
        {
            return qt == QuestionType.Demographic_Dept
                    || qt == QuestionType.Demographic_Site
                    || qt == QuestionType.Demographic_Level
                    || qt == QuestionType.Demographic_EmployeeType;
        }
    }
}
