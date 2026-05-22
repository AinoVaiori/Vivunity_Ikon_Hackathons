using Vivunity;
using System.Text.Json;

public partial class VivunityApp
{
    private async Task<List<UserMatch>> LoadMatchesForUserAsync(Guid userId)
    {
        var matches = await Db.QueryAsync(app, DbName,
            "SELECT user_id, matched_user_id, score, rationale, red_flags, suggested_roles, saved, computed_at FROM user_matches WHERE user_id = @uid ORDER BY score DESC",
            [("@uid", userId.ToString())],
            r => new UserMatch
            {
                UserId = Guid.Parse(r.GetString(0)),
                MatchedUserId = Guid.Parse(r.GetString(1)),
                Score = r.GetDouble(2),
                Rationale = r.GetString(3),
                RedFlags = JsonSerializer.Deserialize<List<string>>(r.GetString(4), _jsonOpts) ?? [],
                SuggestedRoles = JsonSerializer.Deserialize<List<string>>(r.GetString(5), _jsonOpts) ?? [],
                Saved = r.GetBoolean(6),
                ComputedAt = r.GetDateTime(7)
            });

        _matches.Value = matches;
        return matches;
    }

    private async Task SaveMatchAsync(UserMatch m)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO user_matches (user_id, matched_user_id, score, rationale, red_flags, suggested_roles, saved)
            VALUES (@uid, @mid, @score, @rat, @flags::jsonb, @roles::jsonb, @saved)
            ON CONFLICT (user_id, matched_user_id) DO UPDATE SET
                score = @score, rationale = @rat, red_flags = @flags::jsonb,
                suggested_roles = @roles::jsonb, computed_at = NOW()
            """,
            ("@uid", m.UserId.ToString()), ("@mid", m.MatchedUserId.ToString()),
            ("@score", m.Score), ("@rat", m.Rationale),
            ("@flags", JsonSerializer.Serialize(m.RedFlags, _jsonOpts)),
            ("@roles", JsonSerializer.Serialize(m.SuggestedRoles, _jsonOpts)),
            ("@saved", m.Saved));
    }

    private async Task ToggleSavedMatchAsync(Guid userId, Guid matchedUserId, bool saved)
    {
        await Db.ExecuteAsync(app, DbName,
            "UPDATE user_matches SET saved = @saved WHERE user_id = @uid AND matched_user_id = @mid",
            ("@uid", userId.ToString()), ("@mid", matchedUserId.ToString()), ("@saved", saved));

        var list = new List<UserMatch>(_matches.Value);
        var idx = list.FindIndex(x => x.UserId == userId && x.MatchedUserId == matchedUserId);
        if (idx >= 0)
        {
            list[idx].Saved = saved;
            _matches.Value = list;
        }
    }
}
