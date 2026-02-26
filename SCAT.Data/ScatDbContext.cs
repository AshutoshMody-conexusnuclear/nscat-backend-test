
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using SCAT.Domain;

using System;
using System.Linq;

namespace SCAT.Data
{
    public class ScatDbContext : IdentityDbContext<UserAccount>
    {
        #region QUESTIONPOOL
        public DbSet<MultiChoiceSelection> MultiChoiceSelection { get; set; }
        public DbSet<QuestionPool> QuestionPool { get; set; }
        public DbSet<StandardAnswers> StandardAnswers { get; set; }
        #endregion

        #region SURVEY
        public DbSet<Survey> Survey { get; set; }
        public DbSet<SurveyElement> SurveyElement { get; set; }
        public DbSet<SurveyResponse> SurveyResponse { get; set; }
        public DbSet<SurveyResponseElement> SurveyResponseElement { get; set; }
        #endregion

        #region INTERVIEW
        public DbSet<Interview> Interview { get; set; }
        public DbSet<InterviewElement> InterviewElement { get; set; }
        public DbSet<InterviewResponse> InterviewResponse { get; set; }
        public DbSet<InterviewResponseElement> InterviewResponseElement { get; set; }
        public DbSet<InterviewResponseTeamMember> InterviewResponseTeamMember { get; set; }
        #endregion

        #region ASSESSMENT
        public DbSet<Assessment> Assessment { get; set; }
        public DbSet<AssessmentTeamLeader> AssessmentTeamLeader { get; set; }
        public DbSet<AssessmentTeamMember> AssessmentTeamMember { get; set; }
        #endregion

        #region LESSONS
        public DbSet<LessonLearnedTag> LessonLearnedTag { get; set; }
        public DbSet<LessonLearned> LessonLearned { get; set; }
        #endregion

        #region OBSERVATION
        public DbSet<Observation> Observation { get; set; }
        #endregion

        #region RECOMMENDATION
        public DbSet<Recommendation> Recommendation { get; set; }
        #endregion

        #region THEMES
        public DbSet<Theme> Theme { get; set; }
        public DbSet<ThemeTaggable> ThemeTaggable { get; set; }
        public DbSet<ThemeTaggableLink> ThemeTaggableLink { get; set; }
        #endregion

        #region ISF
        public DbSet<Isf> Isf { get; set; }
        public DbSet<IsfLevel1> IsfLevel1 { get; set; }
        public DbSet<IsfLevel2> IsfLevel2 { get; set; }
        #endregion

        #region MEMBERS
        public DbSet<Utility> Utility { get; set; }
        public DbSet<UserAccount> UserAccount { get; set; }
        #endregion

        #region TRAINING
        public DbSet<TrainingSession> TrainingSession { get; set; }
        #endregion

        public ScatDbContext(DbContextOptions<ScatDbContext> options) : base(options)
        {
        }

        public UserAccount GetUserAccount(string userEmail)
        {
            string normalizedEmail = userEmail.ToUpper();
            var result = UserAccount
                .Include(x => x.OwnerUtility)
                .Where(x => x.NormalizedEmail == normalizedEmail)
                .FirstOrDefault();
            if (result == null)
            {
                throw new Exception("Unknown user:" + userEmail);
            }
            return result;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<QuestionPool>()
                .HasMany(qp => qp.MultiChoiceAnswers)
                .WithOne(mcp => mcp.QuestionPool)
                .IsRequired();

            modelBuilder.Entity<ThemeTaggableLink>()
                .HasOne(x => x.ThemeTaggable)
                .WithMany(x => x.ThemesLink)
                .HasForeignKey(x => x.ThemeTaggableId);
            modelBuilder.Entity<ThemeTaggableLink>()
                .HasOne(x => x.Theme)
                .WithMany(x => x.TaggableLink)
                .HasForeignKey(x => x.ThemeId);

            modelBuilder.Entity<Theme>()
                .HasOne<Utility>()
                .WithMany()
                .HasForeignKey(x => x.OwnerUtilityId);

            modelBuilder.Entity<AssessmentTeamLeader>()
                .HasKey(x => new { x.AssessmentId, x.MemberId});

            modelBuilder.Entity<AssessmentTeamMember>()
                .HasKey(x => new { x.AssessmentId, x.MemberId });

            modelBuilder.Entity<LessonLearnedTag>()
                .HasKey(x => x.Tag);

            modelBuilder.Entity<UserAccount>()
                .HasOne(e => e.OwnerUtility)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            SeedData.SeedStaticData(modelBuilder);
        }
    }
}