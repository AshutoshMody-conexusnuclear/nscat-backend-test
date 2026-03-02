using System;

namespace SCAT.Domain
{
    public enum TrainingRole
    {
        TeamLead = 1,
        InterviewTeamMember,
        HostPeer,
        SiteCoordinator,
        ExecutiveSponsor,
        FleetLead,
        AdminSupport
    }

    public class TrainingSession
    {
        public int Id { get; set; }
        public UserAccount Trainee { get; set; }
        public string Location { get; set; }
        public DateTime Date { get; set; }
        public TrainingRole Role { get; set; }
    }
}
