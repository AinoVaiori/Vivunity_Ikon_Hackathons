using Vivunity;
using System.Text.Json;

public partial class VivunityApp
{
    private async Task SaveProfileAsync(Profile profile)
    {
        await Db.ExecuteAsync(app, DbName, """
            UPDATE profiles SET
                avatar = @avatar, avatar_mime = @amime,
                profile_text = @ptext,
                skills = @skills::jsonb, interests = @interests::jsonb,
                preferred_roles = @roles::jsonb, experience_level = @exp,
                github_url = @github, linkedin_url = @linkedin,
                looking_for_team = @looking, contact_email = @cemail,
                current_hackathon_id = @chid
            WHERE user_id = @uid
            """,
            ("@uid", profile.UserId.ToString()),
            ("@avatar", profile.Avatar),
            ("@amime", profile.AvatarMime),
            ("@ptext", profile.ProfileText),
            ("@skills", JsonSerializer.Serialize(profile.Skills, _jsonOpts)),
            ("@interests", JsonSerializer.Serialize(profile.Interests, _jsonOpts)),
            ("@roles", JsonSerializer.Serialize(profile.PreferredRoles, _jsonOpts)),
            ("@exp", profile.Experience.ToString()),
            ("@github", profile.GithubUrl),
            ("@linkedin", profile.LinkedinUrl),
            ("@looking", profile.LookingForTeam),
            ("@cemail", profile.ContactEmail),
            ("@chid", profile.CurrentHackathonId?.ToString()));

        var dict = new Dictionary<Guid, Profile>(_profiles.Value) { [profile.UserId] = profile };
        _profiles.Value = dict;
    }

    private async Task SaveUserDisplayNameAsync(Guid userId, string name)
    {
        await Db.ExecuteAsync(app, DbName,
            "UPDATE users SET display_name = @name WHERE id = @uid",
            ("@uid", userId.ToString()), ("@name", name));

        if (_users.Value.TryGetValue(userId, out var u))
        {
            u.DisplayName = name;
            _users.Value = new Dictionary<Guid, VivUser>(_users.Value);
        }
    }
}
