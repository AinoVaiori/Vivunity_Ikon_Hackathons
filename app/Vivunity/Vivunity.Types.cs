public enum UserRole { Participant, Organiser, Judge, Admin }
public enum ExperienceLevel { Beginner, Intermediate, Advanced, Expert }
public enum TeamStatus { Forming, Active, Completed, Disbanded, WrappedUp }
public enum InvitationStatus { Pending, Accepted, Declined }
public enum ApplicationStatus { Pending, Approved, Rejected }
public enum SubmissionStatus { Draft, Submitted, UnderReview, Reviewed }

public enum VivPage
{
    Landing, Profile, Matches, Hackathons, HackathonDetail,
    Messages, Dashboard, TeamRoom, Submission, Judging, Organiser, Admin,
    Vivi,
    Faq, Privacy, Terms
}

public sealed class ViviMessage
{
    public string Role { get; set; } = "user";
    public string Content { get; set; } = "";
    public List<string> ToolCalls { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class VivUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Participant;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Profile
{
    public Guid UserId { get; set; }
    public byte[]? Avatar { get; set; }
    public string? AvatarMime { get; set; }
    public string ProfileText { get; set; } = "";
    public List<string> Skills { get; set; } = [];
    public List<string> Interests { get; set; } = [];
    public List<string> PreferredRoles { get; set; } = [];
    public ExperienceLevel Experience { get; set; } = ExperienceLevel.Beginner;
    public string GithubUrl { get; set; } = "";
    public string LinkedinUrl { get; set; } = "";
    public bool LookingForTeam { get; set; }
    public string ContactEmail { get; set; } = "";
    public Guid? CurrentHackathonId { get; set; }
}

public sealed class UserMatch
{
    public Guid UserId { get; set; }
    public Guid MatchedUserId { get; set; }
    public double Score { get; set; }
    public string Rationale { get; set; } = "";
    public List<string> RedFlags { get; set; } = [];
    public List<string> SuggestedRoles { get; set; } = [];
    public DateTimeOffset ComputedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool Saved { get; set; }
}

public sealed class Team
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public Guid? HackathonId { get; set; }
    public string Description { get; set; } = "";
    public int TargetSize { get; set; } = 4;
    public bool IsSeekingMembers { get; set; } = true;
    public List<string> SeekingRoles { get; set; } = [];
    public TeamStatus Status { get; set; } = TeamStatus.Forming;
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class TeamMember
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "";
    public bool IsLeader { get; set; }
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class TeamInvitation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TeamId { get; set; }
    public Guid InviterId { get; set; }
    public Guid InviteeId { get; set; }
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    public string Message { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Hackathon
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string TagLine { get; set; } = "";
    public DateTimeOffset StartDate { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset EndDate { get; set; } = DateTimeOffset.UtcNow.AddDays(2);
    public string Location { get; set; } = "";
    public byte[]? Logo { get; set; }
    public string? LogoMime { get; set; }
    public string PrimaryColor { get; set; } = "#6366f1";
    public int MinTeamSize { get; set; } = 2;
    public int MaxTeamSize { get; set; } = 6;
    public bool IsActive { get; set; } = true;
    public string Status { get; set; } = "Draft";
    public HackathonContent Content { get; set; } = new();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class HackathonContent
{
    public string DescriptionMd { get; set; } = "";
    public string RulesMd { get; set; } = "";
    public List<ScheduleEntry> Schedule { get; set; } = [];
    public List<TrackContent> Tracks { get; set; } = [];
    public List<PrizeContent> Prizes { get; set; } = [];
    public List<SponsorContent> Sponsors { get; set; } = [];
    public List<ChannelContent> Channels { get; set; } = [];
    public List<FaqContent> Faq { get; set; } = [];
}

public sealed class ScheduleEntry
{
    public string Time { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Location { get; set; } = "";
}

public sealed class TrackContent
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public List<ChallengeContent> Challenges { get; set; } = [];
}

public sealed class ChallengeContent
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string SponsorName { get; set; } = "";
}

public sealed class PrizeContent
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Value { get; set; } = "";
    public string Category { get; set; } = "";
}

public sealed class SponsorContent
{
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public string Tier { get; set; } = "";
}

public sealed class ChannelContent
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Url { get; set; } = "";
}

public sealed class FaqContent
{
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
}

public sealed class ParticipantApplication
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid HackathonId { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Submission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid HackathonId { get; set; }
    public Guid? TeamId { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = "";
    public string DescriptionMd { get; set; } = "";
    public List<string> Links { get; set; } = [];
    public byte[]? File { get; set; }
    public string? FileMime { get; set; }
    public string? FileName { get; set; }
    public string SubmissionType { get; set; } = "team";
    public SubmissionStatus Status { get; set; } = SubmissionStatus.Draft;
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class JudgingCriterion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid HackathonId { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int MaxScore { get; set; } = 10;
    public double Weight { get; set; } = 1.0;
    public int OrderIndex { get; set; }
}

public sealed class HackathonJudge
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid HackathonId { get; set; }
    public Guid? UserId { get; set; }
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class SubmissionScore
{
    public Guid SubmissionId { get; set; }
    public Guid CriteriaId { get; set; }
    public Guid JudgeId { get; set; }
    public int Score { get; set; }
    public string Comment { get; set; } = "";
}

public sealed class LlmScore
{
    public Guid CriteriaId { get; set; }
    public int Score { get; set; }
    public string Rationale { get; set; } = "";
}

public sealed class LeaderboardRow
{
    public Guid SubmissionId { get; set; }
    public string Title { get; set; } = "";
    public string TeamName { get; set; } = "";
    public double WeightedScore { get; set; }
    public Dictionary<Guid, double> CriteriaScores { get; set; } = new();
}

public sealed class DirectMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SenderId { get; set; }
    public Guid RecipientId { get; set; }
    public string Content { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class OrganiserChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid HackathonId { get; set; }
    public string Role { get; set; } = "user";
    public string Content { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class TeamChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TeamId { get; set; }
    public Guid? UserId { get; set; }
    public string Content { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class MatchResult
{
    public double Score { get; set; }
    public string Rationale { get; set; } = "";
    public List<string> RedFlags { get; set; } = [];
    public List<string> SuggestedRoles { get; set; } = [];
}

public sealed class ProfileReview
{
    public string Feedback { get; set; } = "";
    public List<string> Suggestions { get; set; } = [];
    public int CompletenessScore { get; set; }
}

public sealed class OrganiserResponse
{
    public string AssistantMessage { get; set; } = "";
    public HackathonContent? UpdatedContent { get; set; }
    public Hackathon? UpdatedHackathon { get; set; }
}

public sealed class TeamAssistantReply
{
    public string Message { get; set; } = "";
}

public sealed class PreScoreResult
{
    public List<LlmScore> Scores { get; set; } = [];
    public string OverallSummary { get; set; } = "";
}

public sealed class TeamMemberRating
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TeamId { get; set; }
    public Guid RaterId { get; set; }
    public Guid RatedUserId { get; set; }
    public int Rating { get; set; } = 5;
    public string Feedback { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class HackathonFeedback
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid HackathonId { get; set; }
    public Guid UserId { get; set; }
    public int OverallRating { get; set; } = 5;
    public int Nps { get; set; } = 5;
    public string WhatWorked { get; set; } = "";
    public string WhatCouldImprove { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Badge
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? HackathonId { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Icon { get; set; } = "award";
    public string Color { get; set; } = "amber";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class UserBadge
{
    public Guid UserId { get; set; }
    public Guid BadgeId { get; set; }
    public DateTimeOffset AwardedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class CheckIn
{
    public Guid HackathonId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset CheckedInAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class AdminInvite
{
    public string Identifier { get; set; } = "";
    public string Note { get; set; } = "";
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ConsumedAt { get; set; }
}
