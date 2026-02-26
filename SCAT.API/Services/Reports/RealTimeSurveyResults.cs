using Microsoft.EntityFrameworkCore;

using SCAT.API.Services.Reports.RTSR;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Data;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using RT = SCAT.API.Services.Reports.ReportTools;

namespace SCAT.API.Services.Reports.RTSR
{
    class Cell
    {
        public int responseCount;
        public int responseSum;
        public double average;
    }

    class TallyColumnKey
    {
        public TallyColumnKey(int surveyElementId, int choiceValue, QuestionType category)
        {
            SurveyElementId1 = surveyElementId;
            ChoiceValue1 = choiceValue;
            Category = category;
            Hash = Tuple.Create(SurveyElementId1, ChoiceValue1, 0, 0).GetHashCode();

        }

        public TallyColumnKey(int surveyElementId1, int choiceValue1, int surveyElementId2, int choiceValue2, QuestionType category)
        {
            SurveyElementId1 = surveyElementId1; // DEPT
            ChoiceValue1 = choiceValue1;         // DEPT
            SurveyElementId2 = surveyElementId2; // SITE
            ChoiceValue2 = choiceValue2;         // SITE
            Category = category;
            Hash = Tuple.Create(SurveyElementId1, ChoiceValue1, SurveyElementId2, ChoiceValue2).GetHashCode();
        }

        public int SurveyElementId1 { get; }
        public int ChoiceValue1 { get; }
        public int SurveyElementId2 { get; }
        public int ChoiceValue2 { get; }
        public QuestionType Category { get; }
        public int Hash { get; }

        public class EqualityComparer : IEqualityComparer<TallyColumnKey>
        {
            public bool Equals(TallyColumnKey x, TallyColumnKey y)
            {
                return x.SurveyElementId1 == y.SurveyElementId1 && x.ChoiceValue1 == y.ChoiceValue1
                    && x.SurveyElementId2 == y.SurveyElementId2 && x.ChoiceValue2 == y.ChoiceValue2;
            }

            public int GetHashCode([DisallowNull] TallyColumnKey obj)
            {
                return obj.Hash;
            }
        }
    }

    class TallyColumn
    {
        public TallyColumn(SurveyElement se, string choiceText, int choiceValue)
        {
            SurveyElementId = se.Id;
            QuestionText = se.QuestionPool.QuestionText;
            this.ChoiceText = choiceText;
            ChoiceValue = choiceValue;
            columnCells = new();
        }

        public int SurveyElementId { get; }
        public string QuestionText { get; }
        public int ChoiceValue { get; }
        public string ChoiceText { get; }
        public int ResponseCount { get; set; }

        // Key is the Survey.SurveyElementId
        public Dictionary<int, Cell> columnCells;
    }

    class Question
    {
        public Question(SurveyElement element)
        {
            surveyElementId = element.Id;
            questionText = element.QuestionPool.QuestionText;
            isfLevel1Id = element.IsfLevel1Id.GetValueOrDefault();
            isfLevel2Id = element.IsfLevel2Id.GetValueOrDefault();
            isfLevel1ShortName = MappingProfile.IsfLevel1ShortName(element.IsfLevel1);
            isfLevel1LongName = MappingProfile.IsfLevel1LongName(element.IsfLevel1);
            isfLevel2ShortName = MappingProfile.IsfLevel2ShortName(element.IsfLevel2);
            isfLevel2LongName = MappingProfile.IsfLevel2LongName(element.IsfLevel2);
        }

        public int surveyElementId;
        public string questionText;

        public int isfLevel1Id;
        public int isfLevel2Id;
        public string isfLevel1ShortName;
        public string isfLevel1LongName;
        public string isfLevel2ShortName;
        public string isfLevel2LongName;

        public int responseCount;
        public int responseSum;
        public List<int> respValues = new();

        public double OverallHi;
        public double OverallLow;
        public double OverallAvg;
        public double OverallSD;
    }

    // Comments for each ISF Level 1
    class CollectedCommentsKey
    {
        public CollectedCommentsKey(IsfLevel1 isfLevel1)
        {
            IsfLevel1Id = isfLevel1.Id;
            IsfLevel1ShortName = MappingProfile.IsfLevel1ShortName(isfLevel1);
            IsfLevel1LongName = MappingProfile.IsfLevel1LongName(isfLevel1);
        }

        public int IsfLevel1Id { get; }
        public string IsfLevel1ShortName { get; }
        public string IsfLevel1LongName { get; }
        public class EqualityComparer : IEqualityComparer<CollectedCommentsKey>
        {
            public bool Equals(CollectedCommentsKey x, CollectedCommentsKey y)
            {
                return x.IsfLevel1Id == y.IsfLevel1Id;
            }

            public int GetHashCode([DisallowNull] CollectedCommentsKey obj)
            {
                return obj.IsfLevel1Id;
            }
        }
    }
    class CollectedComment
    {
        public CollectedComment(SurveyResponseElement sre, string departmentName, int departmentChoice)
        {
            SurveyElementId = sre.SurveyElementId;
            DepartmentChoice = departmentChoice;
            DepartmentName = departmentName;
            CommentText = sre.Comment.Text;
        }

        public int SurveyElementId { get; }
        public int DepartmentChoice { get; }
        public string DepartmentName { get; }
        public string CommentText { get; }
    }
}

namespace SCAT.API.Services.Reports
{
    public class RealTimeSurveyResults
    {
        // Number of questions which must be answered in order for department to be displayed with comments, instead of ConfidentialtyDept text.
        private readonly string ConfidentialtyDept = "Limited Responses";

        private readonly Dictionary<TallyColumnKey, TallyColumn> tallyColumns = new(new TallyColumnKey.EqualityComparer());
        private readonly Dictionary<CollectedCommentsKey, List<CollectedComment>> collectedComments = new(new CollectedCommentsKey.EqualityComparer());
        private readonly Dictionary<int, Question> questionColumn = new(); // Key is the Survey.SurveyElementId
        private readonly Dictionary<Tuple<int, int>, int> RespCountByQuestAndDept = new(); // Key is (Survey.SurveyElementId, Department Choice)

        private readonly ScatDbContext dbContext;
        private readonly int commentConfidentialityThreshold;
        private int totalResponseCount;
        private string surveyTitle;
        private bool surveyHasSiteQuestions;
        public string SurveyGuid { get; private set; }

        public RealTimeSurveyResults(ScatDbContext dbContext, int commentConfidentialityThreshold)
        {
            this.dbContext = dbContext;
            this.commentConfidentialityThreshold = commentConfidentialityThreshold;
        }

        public async Task RunReport(string userEmail, bool isUtilityAdmin, int surveyId, double lowSdLimit, double highSdLimit)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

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
                .Where(s => 
                    s.Id == surveyId && s.OwnerAssessment.Locked == false &&
                     (s.OwnerAssessment.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                      ||
                      s.OwnerAssessment.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                      ||
                      s.OwnerAssessment.AssessmentTeam.Any(atl => atl.MemberId == user.Id))
                )
                .FirstOrDefaultAsync();

            if (survey == null)
            {
                ScatException.Throw("No such survey or not accessible.", ScatException.ErrorCode.BadRequest);
            }

            surveyTitle = survey.Title;
            SurveyGuid = survey.LinkGuid.ToString().ToUpper();

            GenerateReportColumns(survey.SurveyElement);
            GenerateReportRows(survey.SurveyElement);

            var responseIds = dbContext.SurveyResponse
                .Where(r => r.SurveyId == surveyId)
                .Select(r => r.Id)
                .ToList();
            totalResponseCount = responseIds.Count;
            foreach (var responseId in responseIds)
            {
                var response = await dbContext.SurveyResponse
                    .Include(r => r.SurveyAnswers)
                        .ThenInclude(sre => sre.SurveyElement)
                            .ThenInclude(sre => sre.IsfLevel1)
                    .Include(r => r.SurveyAnswers)
                        .ThenInclude(sre => sre.SurveyElement)
                            .ThenInclude(se => se.QuestionPool)
                                .ThenInclude(qp => qp.MultiChoiceAnswers)
                    .Include(r => r.SurveyAnswers)
                        .ThenInclude(sre => sre.Comment)
                    .Where(r => r.Id == responseId)
                    .FirstOrDefaultAsync();
                if (response != null)
                {
                    Tally(response);
                    CollectComments(response);
                }
            }

            RunCalculations(lowSdLimit, highSdLimit);
        }

        public MemoryStream CsvResults()
        {
            var tallyColumnKeys = CollectTallyColumnKeys();

            MemoryStream memoryStream = new();
            StreamWriter csv = new(memoryStream);

            // Column titles
            csv.Write($"{RT.QQ(surveyTitle)},{SurveyGuid},,,,,,");
            foreach (var tck in tallyColumnKeys)
            {
                var tc = tallyColumns[tck];
                string questionText = tck.Category switch
                {
                    QuestionType.Demographic_Dept => "Department",
                    QuestionType.Demographic_Site => "Site",
                    _ => tc.QuestionText
                };
                csv.Write($",{ RT.QQ(questionText + ':' + tc.ChoiceText)}");
            }
            csv.Write(Environment.NewLine);

            // Column rsponse counts
            csv.Write($"Total Response Count,{totalResponseCount},,,,,,");
            foreach (var tck in tallyColumnKeys)
            {
                var tc = tallyColumns[tck];
                csv.Write($",{tc.ResponseCount}");
            }
            csv.Write(Environment.NewLine);

            csv.WriteLine("Question,Trait,Attribute,High,Low,Avg,SD,Count");
            var orderedQuestions = questionColumn.Values
                .OrderBy(x => x.isfLevel1Id)
                .ThenBy(x => x.isfLevel2Id)
                .ThenBy(x => x.surveyElementId);
            foreach (var q in orderedQuestions)
            {
                string level1Name = !string.IsNullOrEmpty(q.isfLevel1ShortName) ? q.isfLevel1ShortName : q.isfLevel1LongName;
                string level2Name = !string.IsNullOrEmpty(q.isfLevel2ShortName) ? q.isfLevel2ShortName : q.isfLevel2LongName;
                csv.Write($"{RT.QQ(q.questionText)}," +
                    $"{RT.QQ(level1Name)}," +
                    $"{RT.QQ(level2Name)}," +
                    $"{RT.CalculatedValueFormat(q.OverallHi)}," +
                    $"{RT.CalculatedValueFormat(q.OverallLow)}," +
                    $"{RT.CalculatedValueFormat(q.OverallAvg)}," +
                    $"{RT.CalculatedValueFormat(q.OverallSD)}," +
                    $"{RT.CalculatedValueFormat(q.responseCount)}");

                foreach (var tck in tallyColumnKeys)
                {
                    var tc = tallyColumns[tck];
                    var cell = tc.columnCells[q.surveyElementId];
#if true
                    csv.Write($",{RT.CalculatedValueFormat(cell.average)}");
#else
                    csv.Write($", {cell.responseSum}/{cell.responseCount}={CellFormat(cell.average)}");
#endif
                }
                csv.Write(Environment.NewLine);
            }

            /*
             * Write Comments
             */
            foreach (var key in collectedComments.Keys.OrderBy(x => x.IsfLevel1Id))
            {
                csv.WriteLine($"{RT.QQ(key.IsfLevel1LongName)}");
                foreach (var comment in collectedComments[key].OrderBy(x => x.DepartmentChoice))
                {
                    string deptDisplay =
                        GetRespCountByQuestAndDept(comment.SurveyElementId, comment.DepartmentChoice) < commentConfidentialityThreshold
                        ? ConfidentialtyDept
                        : comment.DepartmentName;

                    csv.WriteLine($"{RT.QQ(deptDisplay)},{RT.QQ(comment.CommentText)}");
                }
            }
            csv.Flush();
            return memoryStream;
        }

        // Creates Tally Columns
        private void GenerateReportColumns(List<SurveyElement> surveyElements)
        {
            /* Determine if the survey has site questions. If so, then Department questions
             * are handled in a special way and excluded here.
             */
            var siteQ = surveyElements
                .Where(se => se.QuestionPool != null && se.QuestionPool.Category == QuestionType.Demographic_Site)
                .FirstOrDefault();
            surveyHasSiteQuestions = siteQ != null;

            foreach (var element in surveyElements)
            {
                if (element.ElementType == SurveyElementType.TextBlock) continue;

                /* We are not putting in Dept columns. These will be added dynamically as Dept/Site combinations */
                if (QuestionTypes.IsDemographic(element.QuestionPool.Category) &&
                    (!surveyHasSiteQuestions || element.QuestionPool.Category != QuestionType.Demographic_Dept))
                {
                    var choices = element.QuestionPool.MultiChoiceAnswers;
                    foreach (var choice in choices)
                    {
                        TallyColumnKey columnKey = new(element.Id, choice.ChoiceValue, element.QuestionPool.Category);
                        TallyColumn column = new(element, choice.ChoiceText, choice.ChoiceValue);
                        tallyColumns.Add(columnKey, column);
                    }
                }
            }
        }

        // Uses Tally Columns
        private void GenerateReportRows(List<SurveyElement> surveyElements)
        {
            foreach (var element in surveyElements)
            {
                if (element.ElementType == SurveyElementType.TextBlock) continue;
                if (QuestionTypes.IsSurveyProper(element.QuestionPool.Category))
                {
                    foreach (var column in tallyColumns.Values)
                    {
                        Cell cell = new();
                        column.columnCells.Add(element.Id, cell);
                    }

                    questionColumn.Add(element.Id, new Question(element));
                }
            }
        }

        private void Tally(SurveyResponse response)
        {
            /* These are the columns that will be affeced by this response. 
             * They are based on the choices made in demographic questions.
             */
            List<TallyColumn> respTallyColumns = new();

            /* Determine which questions refer to columns and which to rows
             * Demographic_Dept questions are handled in a special way. They are
             * not initially in the tallyColumns, but need to be put there in combination
             * with Demographic_Site
             * The same Dept may be in multiple Sites and we must
             * accumulate tallies to the right Site/Dept combination.
             * 
             * All this complication comes about because we have no knowledge of which departments
             * are in which sites. We infer it from the survey answers.
             */
            foreach (var sre in response.SurveyAnswers)
            {
                if (sre.SurveyElement.QuestionPool.Category == QuestionType.Demographic_Dept && surveyHasSiteQuestions)
                {
                    TallyColumnKey tck = GenerateDeptSiteTallyColumn(response, sre);
                    respTallyColumns.Add(tallyColumns[tck]);
                }
                else
                {
                    TallyColumnKey tck = new(sre.SurveyElementId, sre.ResponseValue, sre.SurveyElement.QuestionPool.Category);
                    if (this.tallyColumns.ContainsKey(tck))
                    {
                        respTallyColumns.Add(tallyColumns[tck]);
                    }
                }
            }

            foreach (var column in respTallyColumns)
            {
                ++column.ResponseCount;
            }

            // Accumulate to cells
            foreach (var sre in response.SurveyAnswers)
            {
                if (QuestionTypes.IsSurveyProper(sre.SurveyElement.QuestionPool.Category))
                {
                    foreach (var column in respTallyColumns)
                    {
                        var cell = column.columnCells[sre.SurveyElementId];
                        if (sre.ResponseValue != 0)
                        {
                            ++cell.responseCount;
                            cell.responseSum += sre.ResponseValue;
                        }
                    }

                    Question question = questionColumn[sre.SurveyElementId];
                    if (sre.ResponseValue != 0)
                    {
                        ++question.responseCount;
                        question.responseSum += sre.ResponseValue;
                        question.respValues.Add(sre.ResponseValue);
                    }
                }
            }
        }

        private void CollectComments(SurveyResponse response)
        {
            (int departmentChoice, string departmentName) = FindResponseDepartment(response.SurveyAnswers);

            foreach (var sre in response.SurveyAnswers)
            {
                if (sre.Comment == null || string.IsNullOrEmpty(sre.Comment.Text)) continue;
                if (!questionColumn.ContainsKey(sre.SurveyElementId)) continue;
                if (sre.SurveyElement.IsfLevel1 == null) continue;

                var key = new CollectedCommentsKey(sre.SurveyElement.IsfLevel1);
                if (!collectedComments.ContainsKey(key))
                {
                    collectedComments.Add(key, new());
                }

                IncRespCountByQuestAndDept(sre.SurveyElementId, departmentChoice);
                collectedComments[key].Add(new CollectedComment(sre, departmentName, departmentChoice));
            }
        }

        private static (int, string) FindResponseDepartment(List<SurveyResponseElement> answers)
        {
            int choiceNum = 0;
            string name = "Department unknown";
            foreach (var sre in answers)
            {
                if (sre.SurveyElement.QuestionPool.Category == QuestionType.Demographic_Dept)
                {
                    var choice = sre.SurveyElement.QuestionPool.MultiChoiceAnswers
                        .Where(x => x.ChoiceValue == sre.ResponseValue)
                        .FirstOrDefault();
                    choiceNum = sre.ResponseValue;
                    name = choice != null ? choice.ChoiceText : name;
                }
            }

            return (choiceNum, name);
        }

        private TallyColumnKey GenerateDeptSiteTallyColumn(SurveyResponse response, SurveyResponseElement sre)
        {
            /* We need to put in a tally column for the dept/site pair, if it doesn't alredy exist */
            SurveyResponseElement dept = sre;
            SurveyResponseElement site = response.SurveyAnswers
                .Where(x => x.SurveyElement.QuestionPool.Category == QuestionType.Demographic_Site)
                .FirstOrDefault();

            /* If we've reached this function then there should exists a site question 
             * and site should not be null, but we continue to check
             */
            TallyColumnKey tck;
            if (site != null)
            {
                 tck = new(
                    dept.SurveyElementId, dept.ResponseValue,
                    site.SurveyElementId, site.ResponseValue, QuestionType.Demographic_Dept);
            }
            else
            {
                tck = new(dept.SurveyElementId, dept.ResponseValue, QuestionType.Demographic_Dept);
            }

            if (!tallyColumns.ContainsKey(tck))
            {
                var deptChoice = dept.SurveyElement.QuestionPool.MultiChoiceAnswers
                    .Where(x => x.ChoiceValue == dept.ResponseValue)
                    .FirstOrDefault();

                string siteChoiceText = string.Empty;
                if (site != null)
                {
                    var siteChoice = site.SurveyElement.QuestionPool.MultiChoiceAnswers
                        .Where(x => x.ChoiceValue == site.ResponseValue)
                        .FirstOrDefault();
                    siteChoiceText = siteChoice.ChoiceText;
                }

                string choiceText = (deptChoice != null ? deptChoice.ChoiceText : string.Empty)
                        + ". / Site:"
                        + siteChoiceText;
                TallyColumn column = new(dept.SurveyElement, choiceText, dept.ResponseValue);
                tallyColumns.Add(tck, column);

                foreach (var question in questionColumn.Values)
                {
                    Cell cell = new();
                    column.columnCells.Add(question.surveyElementId, cell);
                }
            }

            return tck;
        }

        private static double StandardDeviation(List<int> sequence, double average)
        {
            double result = 0;

            if (sequence.Count > 0)
            {
                double sum = sequence.Sum(d => Math.Pow(d - average, 2));
                result = Math.Sqrt( sum / sequence.Count );
            }
            return result;
        }

        private void RunCalculations(double lowSdLimit, double highSdLimit)
        {
            foreach (var question in questionColumn.Values)
            {
                question.OverallAvg = question.responseCount > 0 ? (double)question.responseSum / (double)question.responseCount : 0;
                question.OverallSD = StandardDeviation(question.respValues, question.OverallAvg);
                question.OverallHi = question.OverallAvg + highSdLimit * question.OverallSD;
                question.OverallLow = question.OverallAvg - lowSdLimit * question.OverallSD;
            }

            foreach (var column in tallyColumns.Values)
            {
                foreach (var cell in column.columnCells.Values)
                {
                    cell.average = cell.responseCount > 0 ? (double)cell.responseSum / (double)cell.responseCount : 0;
                }
            }
        }

        private List<TallyColumnKey> CollectTallyColumnKeys()
        {
            var deptColKeys = tallyColumns.Keys.Where(k => k.Category == QuestionType.Demographic_Dept)
                .OrderBy(x => x.SurveyElementId1).ThenBy(x => x.ChoiceValue1);

            var levelColKeys = tallyColumns.Keys.Where(k => k.Category == QuestionType.Demographic_Level)
                .OrderBy(x => x.SurveyElementId1).ThenBy(x => x.ChoiceValue1);

            var tenureColKeys = tallyColumns.Keys.Where(k => k.Category == QuestionType.Demographic_Tenure)
                .OrderBy(x => x.SurveyElementId1).ThenBy(x => x.ChoiceValue1);

            var empTypeColKeys = tallyColumns.Keys.Where(k => k.Category == QuestionType.Demographic_EmployeeType)
                .OrderBy(x => x.SurveyElementId1).ThenBy(x => x.ChoiceValue1);

            var otherColKeys = tallyColumns.Keys.Where(k => !QuestionTypes.IsDemographicSpecial(k.Category))
                .OrderBy(x => x.SurveyElementId1).ThenBy(x => x.ChoiceValue1);

            var siteColKeys = tallyColumns.Keys.Where(k => k.Category == QuestionType.Demographic_Site)
                .OrderBy(x => x.SurveyElementId1).ThenBy(x => x.ChoiceValue1).ToList();

            // Merge in the department keys with the site keys
            if (surveyHasSiteQuestions)
            {
                foreach (var deptKey in deptColKeys)
                {
                    var deptKeyDeptChoice = deptKey.ChoiceValue1;
                    var deptKeySiteChoice = deptKey.ChoiceValue2;

                    for (int ix = 0; ix < siteColKeys.Count; ++ix)
                    {
                        var siteKey = siteColKeys[ix];
                        if (deptKeySiteChoice == siteKey.ChoiceValue1)
                        {
                            siteColKeys.Insert(ix, deptKey);
                            break;
                        }
                    }
                }
            }

            var tallyColumnKeys = siteColKeys;
            if (!surveyHasSiteQuestions)
            {
                tallyColumnKeys.AddRange(deptColKeys);
            }
            tallyColumnKeys.AddRange(levelColKeys);
            tallyColumnKeys.AddRange(tenureColKeys);
            tallyColumnKeys.AddRange(empTypeColKeys);
            tallyColumnKeys.AddRange(otherColKeys);

            return tallyColumnKeys;
        }

        private void IncRespCountByQuestAndDept(int surveyElementId, int departmentChoice)
        {
            var key = new Tuple<int, int>(surveyElementId, departmentChoice);
            if (!RespCountByQuestAndDept.ContainsKey(key))
            {
                RespCountByQuestAndDept[key] = 1;
            }
            else
            {
                ++RespCountByQuestAndDept[key];
            }
        }
        private int GetRespCountByQuestAndDept(int surveyElementId, int departmentChoice)
        {
            var key = new Tuple<int, int>(surveyElementId, departmentChoice);
            if (RespCountByQuestAndDept.ContainsKey(key)) return RespCountByQuestAndDept[key];
            return 0;
        }
    }
}
