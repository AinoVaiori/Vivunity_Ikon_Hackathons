using Vivunity;
using System.Text.Json;

public partial class VivunityApp
{
    private const string DbName = "vivunity";

    private static readonly string[] SuperAdminEmails =
    [
        "juhani.honkala@ikon.live"
    ];

    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private async Task InitializeStorageAsync()
    {
        try
        {
            await Db.ExecuteBatchAsync(app, DbName, """
                DROP TABLE IF EXISTS questionnaire_answers CASCADE;
                DROP TABLE IF EXISTS question_weights CASCADE;
                DROP TABLE IF EXISTS hackathon_tracks CASCADE;
                DROP TABLE IF EXISTS hackathon_challenges CASCADE;
                DROP TABLE IF EXISTS hackathon_prizes CASCADE;
                DROP TABLE IF EXISTS hackathon_sponsors CASCADE;
                DROP TABLE IF EXISTS hackathon_channels CASCADE;
                DROP TABLE IF EXISTS hackathon_faq CASCADE;
                DROP TABLE IF EXISTS feedback_questions CASCADE;
                DROP TABLE IF EXISTS hackathon_feedback_questions CASCADE;
                DROP TABLE IF EXISTS hackathon_feedback_responses CASCADE;
                DROP TABLE IF EXISTS platform_feedback CASCADE;
                DROP TABLE IF EXISTS badges CASCADE;
                DROP TABLE IF EXISTS user_badges CASCADE;
                DROP TABLE IF EXISTS checkins CASCADE;
                DROP TABLE IF EXISTS team_member_ratings CASCADE;
                DROP TABLE IF EXISTS hackathon_applications CASCADE;
                DROP TABLE IF EXISTS saved_matches CASCADE;

                CREATE TABLE IF NOT EXISTS users (
                    id TEXT PRIMARY KEY,
                    email TEXT NOT NULL DEFAULT '',
                    display_name TEXT NOT NULL DEFAULT '',
                    role TEXT NOT NULL DEFAULT 'Participant',
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS profiles (
                    user_id TEXT PRIMARY KEY REFERENCES users(id) ON DELETE CASCADE,
                    avatar BYTEA,
                    avatar_mime TEXT,
                    profile_text TEXT NOT NULL DEFAULT '',
                    skills JSONB NOT NULL DEFAULT '[]',
                    interests JSONB NOT NULL DEFAULT '[]',
                    preferred_roles JSONB NOT NULL DEFAULT '[]',
                    experience_level TEXT NOT NULL DEFAULT 'Beginner',
                    github_url TEXT NOT NULL DEFAULT '',
                    linkedin_url TEXT NOT NULL DEFAULT '',
                    looking_for_team BOOLEAN NOT NULL DEFAULT FALSE,
                    contact_email TEXT NOT NULL DEFAULT '',
                    current_hackathon_id TEXT
                );

                CREATE TABLE IF NOT EXISTS user_matches (
                    user_id TEXT NOT NULL,
                    matched_user_id TEXT NOT NULL,
                    score DOUBLE PRECISION NOT NULL DEFAULT 0,
                    rationale TEXT NOT NULL DEFAULT '',
                    red_flags JSONB NOT NULL DEFAULT '[]',
                    suggested_roles JSONB NOT NULL DEFAULT '[]',
                    saved BOOLEAN NOT NULL DEFAULT FALSE,
                    computed_at TIMESTAMPTZ DEFAULT NOW(),
                    PRIMARY KEY (user_id, matched_user_id)
                );

                CREATE TABLE IF NOT EXISTS hackathons (
                    id TEXT PRIMARY KEY,
                    name TEXT NOT NULL,
                    slug TEXT UNIQUE NOT NULL,
                    tagline TEXT NOT NULL DEFAULT '',
                    start_date TIMESTAMPTZ NOT NULL,
                    end_date TIMESTAMPTZ NOT NULL,
                    location TEXT NOT NULL DEFAULT '',
                    logo BYTEA,
                    logo_mime TEXT,
                    primary_color TEXT NOT NULL DEFAULT '#6366f1',
                    min_team_size INTEGER NOT NULL DEFAULT 2,
                    max_team_size INTEGER NOT NULL DEFAULT 6,
                    is_active BOOLEAN NOT NULL DEFAULT TRUE,
                    status TEXT NOT NULL DEFAULT 'Draft',
                    content_json JSONB NOT NULL DEFAULT '{}',
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS hackathon_organisers (
                    user_id TEXT NOT NULL,
                    hackathon_id TEXT NOT NULL REFERENCES hackathons(id) ON DELETE CASCADE,
                    PRIMARY KEY (user_id, hackathon_id)
                );

                CREATE TABLE IF NOT EXISTS participant_applications (
                    id TEXT PRIMARY KEY,
                    user_id TEXT NOT NULL,
                    hackathon_id TEXT NOT NULL REFERENCES hackathons(id) ON DELETE CASCADE,
                    status TEXT NOT NULL DEFAULT 'Pending',
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS teams (
                    id TEXT PRIMARY KEY,
                    name TEXT NOT NULL,
                    hackathon_id TEXT,
                    description TEXT NOT NULL DEFAULT '',
                    target_size INTEGER NOT NULL DEFAULT 4,
                    is_seeking_members BOOLEAN NOT NULL DEFAULT TRUE,
                    seeking_roles JSONB NOT NULL DEFAULT '[]',
                    status TEXT NOT NULL DEFAULT 'Forming',
                    created_by TEXT NOT NULL,
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS team_members (
                    team_id TEXT NOT NULL REFERENCES teams(id) ON DELETE CASCADE,
                    user_id TEXT NOT NULL,
                    role TEXT NOT NULL DEFAULT '',
                    is_leader BOOLEAN NOT NULL DEFAULT FALSE,
                    joined_at TIMESTAMPTZ DEFAULT NOW(),
                    PRIMARY KEY (team_id, user_id)
                );

                CREATE TABLE IF NOT EXISTS team_invitations (
                    id TEXT PRIMARY KEY,
                    team_id TEXT NOT NULL REFERENCES teams(id) ON DELETE CASCADE,
                    inviter_id TEXT NOT NULL,
                    invitee_id TEXT NOT NULL,
                    status TEXT NOT NULL DEFAULT 'Pending',
                    message TEXT NOT NULL DEFAULT '',
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS submissions (
                    id TEXT PRIMARY KEY,
                    hackathon_id TEXT NOT NULL,
                    team_id TEXT,
                    user_id TEXT NOT NULL,
                    title TEXT NOT NULL,
                    description_md TEXT NOT NULL DEFAULT '',
                    links_json JSONB NOT NULL DEFAULT '[]',
                    file BYTEA,
                    file_mime TEXT,
                    file_name TEXT,
                    submission_type TEXT NOT NULL DEFAULT 'team',
                    status TEXT NOT NULL DEFAULT 'Draft',
                    submitted_at TIMESTAMPTZ,
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS judging_criteria (
                    id TEXT PRIMARY KEY,
                    hackathon_id TEXT NOT NULL REFERENCES hackathons(id) ON DELETE CASCADE,
                    name TEXT NOT NULL,
                    description TEXT NOT NULL DEFAULT '',
                    max_score INTEGER NOT NULL DEFAULT 10,
                    weight DOUBLE PRECISION NOT NULL DEFAULT 1.0,
                    order_index INTEGER NOT NULL DEFAULT 0
                );

                CREATE TABLE IF NOT EXISTS hackathon_judges (
                    id TEXT PRIMARY KEY,
                    hackathon_id TEXT NOT NULL REFERENCES hackathons(id) ON DELETE CASCADE,
                    user_id TEXT,
                    email TEXT NOT NULL DEFAULT '',
                    name TEXT NOT NULL DEFAULT '',
                    status TEXT NOT NULL DEFAULT 'Pending',
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS submission_scores (
                    submission_id TEXT NOT NULL,
                    criteria_id TEXT NOT NULL,
                    judge_id TEXT NOT NULL,
                    score INTEGER NOT NULL DEFAULT 0,
                    comment TEXT NOT NULL DEFAULT '',
                    PRIMARY KEY (submission_id, criteria_id, judge_id)
                );

                CREATE TABLE IF NOT EXISTS messages (
                    id TEXT PRIMARY KEY,
                    sender_id TEXT NOT NULL,
                    recipient_id TEXT NOT NULL,
                    content TEXT NOT NULL,
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS organiser_chat_messages (
                    id TEXT PRIMARY KEY,
                    hackathon_id TEXT NOT NULL REFERENCES hackathons(id) ON DELETE CASCADE,
                    role TEXT NOT NULL,
                    content TEXT NOT NULL,
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS team_member_ratings (
                    id TEXT PRIMARY KEY,
                    team_id TEXT NOT NULL,
                    rater_id TEXT NOT NULL,
                    rated_user_id TEXT NOT NULL,
                    rating INTEGER NOT NULL DEFAULT 5,
                    feedback TEXT NOT NULL DEFAULT '',
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS hackathon_feedback (
                    id TEXT PRIMARY KEY,
                    hackathon_id TEXT NOT NULL,
                    user_id TEXT NOT NULL,
                    overall_rating INTEGER NOT NULL DEFAULT 5,
                    nps INTEGER NOT NULL DEFAULT 5,
                    what_worked TEXT NOT NULL DEFAULT '',
                    what_could_improve TEXT NOT NULL DEFAULT '',
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS badges (
                    id TEXT PRIMARY KEY,
                    hackathon_id TEXT,
                    name TEXT NOT NULL,
                    description TEXT NOT NULL DEFAULT '',
                    icon TEXT NOT NULL DEFAULT 'award',
                    color TEXT NOT NULL DEFAULT 'amber',
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS user_badges (
                    user_id TEXT NOT NULL,
                    badge_id TEXT NOT NULL REFERENCES badges(id) ON DELETE CASCADE,
                    awarded_at TIMESTAMPTZ DEFAULT NOW(),
                    PRIMARY KEY (user_id, badge_id)
                );

                CREATE TABLE IF NOT EXISTS checkins (
                    hackathon_id TEXT NOT NULL,
                    user_id TEXT NOT NULL,
                    checked_in_at TIMESTAMPTZ DEFAULT NOW(),
                    PRIMARY KEY (hackathon_id, user_id)
                );

                CREATE TABLE IF NOT EXISTS admin_invites (
                    identifier TEXT PRIMARY KEY,
                    note TEXT NOT NULL DEFAULT '',
                    created_by TEXT,
                    created_at TIMESTAMPTZ DEFAULT NOW(),
                    consumed_at TIMESTAMPTZ
                );

                CREATE TABLE IF NOT EXISTS team_chat_messages (
                    id TEXT PRIMARY KEY,
                    team_id TEXT NOT NULL REFERENCES teams(id) ON DELETE CASCADE,
                    user_id TEXT,
                    content TEXT NOT NULL,
                    created_at TIMESTAMPTZ DEFAULT NOW()
                );

                INSERT INTO admin_invites (identifier, note)
                VALUES ('juhani.honkala@ikon.live', 'seeded default admin')
                ON CONFLICT (identifier) DO NOTHING;
                """);

            Log.Instance.Info("Vivunity storage initialized");
        }
        catch (Exception ex)
        {
            Log.Instance.Warning($"Storage init failed: {ex.Message}");
        }
    }

    private async Task LoadCoreDataAsync()
    {
        try
        {
            var users = await Db.QueryAsync(app, DbName,
                "SELECT id, email, display_name, role, created_at FROM users",
                r => new VivUser
                {
                    Id = Guid.Parse(r.GetString(0)),
                    Email = r.GetString(1),
                    DisplayName = r.GetString(2),
                    Role = Enum.TryParse<UserRole>(r.GetString(3), out var ro) ? ro : UserRole.Participant,
                    CreatedAt = r.GetDateTime(4)
                });
            _users.Value = users.ToDictionary(u => u.Id);

            var profiles = await Db.QueryAsync(app, DbName,
                "SELECT user_id, avatar, avatar_mime, profile_text, skills, interests, preferred_roles, experience_level, github_url, linkedin_url, looking_for_team, contact_email, current_hackathon_id FROM profiles",
                r => new Profile
                {
                    UserId = Guid.Parse(r.GetString(0)),
                    Avatar = r.IsDBNull(1) ? null : (byte[])r.GetValue(1),
                    AvatarMime = r.IsDBNull(2) ? null : r.GetString(2),
                    ProfileText = r.GetString(3),
                    Skills = JsonSerializer.Deserialize<List<string>>(r.GetString(4), _jsonOpts) ?? [],
                    Interests = JsonSerializer.Deserialize<List<string>>(r.GetString(5), _jsonOpts) ?? [],
                    PreferredRoles = JsonSerializer.Deserialize<List<string>>(r.GetString(6), _jsonOpts) ?? [],
                    Experience = Enum.TryParse<ExperienceLevel>(r.GetString(7), out var e) ? e : ExperienceLevel.Beginner,
                    GithubUrl = r.GetString(8),
                    LinkedinUrl = r.GetString(9),
                    LookingForTeam = r.GetBoolean(10),
                    ContactEmail = r.GetString(11),
                    CurrentHackathonId = r.IsDBNull(12) ? null : Guid.Parse(r.GetString(12))
                });
            _profiles.Value = profiles.ToDictionary(p => p.UserId);

            await LoadTeamsAsync();
            await LoadHackathonsAsync();
            await LoadSubmissionsAsync();
            await LoadExtrasAsync();
        }
        catch (Exception ex)
        {
            Log.Instance.Warning($"LoadCoreData failed: {ex.Message}");
        }
    }

    private async Task<Guid> EnsureUserAsync(string externalId, string displayName)
    {
        var id = Guid.TryParse(externalId, out var parsed) ? parsed : Guid.NewGuid();

        var adminCount = await Db.ScalarAsync<long>(app, DbName,
            "SELECT COUNT(*) FROM users WHERE role = @role",
            ("@role", UserRole.Admin.ToString()));

        string? profileEmail = null;
        try
        {
            var profile = await IkonBackend.Instance.GetProfileAsync(app.GlobalState.SpaceId, externalId);
            profileEmail = profile?.Email?.Trim().ToLowerInvariant();
        }
        catch (Exception ex)
        {
            Log.Instance.Warning($"Profile lookup failed for {externalId}: {ex.Message}");
        }

        var inviteMatched = false;
        foreach (var candidate in new[] { profileEmail, externalId, displayName })
        {
            if (!string.IsNullOrWhiteSpace(candidate) && await ConsumeAdminInviteAsync(candidate))
            {
                inviteMatched = true;
                break;
            }
        }

        var isSuperAdmin = SuperAdminEmails.Contains(profileEmail ?? "", StringComparer.OrdinalIgnoreCase);
        var shouldPromote = adminCount == 0 || inviteMatched || isSuperAdmin;
        var initialRole = shouldPromote ? UserRole.Admin.ToString() : UserRole.Participant.ToString();

        await Db.ExecuteAsync(app, DbName,
            "INSERT INTO users (id, display_name, role) VALUES (@id, @name, @role) ON CONFLICT (id) DO NOTHING",
            ("@id", id.ToString()), ("@name", displayName), ("@role", initialRole));

        if (shouldPromote)
        {
            await Db.ExecuteAsync(app, DbName,
                "UPDATE users SET role = @role WHERE id = @id",
                ("@id", id.ToString()), ("@role", UserRole.Admin.ToString()));
            var reason = isSuperAdmin ? "super-admin email" : (inviteMatched ? "admin invite" : "first user");
            Log.Instance.Info($"Promoted {displayName} to Admin ({reason})");
        }

        await Db.ExecuteAsync(app, DbName,
            "INSERT INTO profiles (user_id) VALUES (@id) ON CONFLICT (user_id) DO NOTHING",
            ("@id", id.ToString()));

        var hackCount = await Db.ScalarAsync<long>(app, DbName, "SELECT COUNT(*) FROM hackathons");
        if (hackCount == 0)
        {
            Log.Instance.Info("No hackathons yet — seeding demo hackathon");
            await SeedDemoHackathonAsync(id);
        }

        var finalRole = shouldPromote ? UserRole.Admin : UserRole.Participant;
        if (_users.Value.TryGetValue(id, out var existing))
        {
            if (shouldPromote && existing.Role != UserRole.Admin)
            {
                existing.Role = UserRole.Admin;
                _users.Value = new Dictionary<Guid, VivUser>(_users.Value);
            }
        }
        else
        {
            var users = new Dictionary<Guid, VivUser>(_users.Value)
            {
                [id] = new VivUser
                {
                    Id = id,
                    DisplayName = displayName,
                    Role = finalRole
                }
            };
            _users.Value = users;
        }

        if (!_profiles.Value.ContainsKey(id))
        {
            var profiles = new Dictionary<Guid, Profile>(_profiles.Value)
            {
                [id] = new Profile { UserId = id }
            };
            _profiles.Value = profiles;
        }

        return id;
    }
}
