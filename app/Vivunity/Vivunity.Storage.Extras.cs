using Vivunity;

public partial class VivunityApp
{
    private async Task LoadExtrasAsync()
    {
        try
        {
            _teamRatings.Value = await Db.QueryAsync(app, DbName,
                "SELECT id, team_id, rater_id, rated_user_id, rating, feedback, created_at FROM team_member_ratings",
                r => new TeamMemberRating
                {
                    Id = Guid.Parse(r.GetString(0)),
                    TeamId = Guid.Parse(r.GetString(1)),
                    RaterId = Guid.Parse(r.GetString(2)),
                    RatedUserId = Guid.Parse(r.GetString(3)),
                    Rating = r.GetInt32(4),
                    Feedback = r.GetString(5),
                    CreatedAt = r.GetDateTime(6)
                });

            _feedbacks.Value = await Db.QueryAsync(app, DbName,
                "SELECT id, hackathon_id, user_id, overall_rating, nps, what_worked, what_could_improve, created_at FROM hackathon_feedback",
                r => new HackathonFeedback
                {
                    Id = Guid.Parse(r.GetString(0)),
                    HackathonId = Guid.Parse(r.GetString(1)),
                    UserId = Guid.Parse(r.GetString(2)),
                    OverallRating = r.GetInt32(3),
                    Nps = r.GetInt32(4),
                    WhatWorked = r.GetString(5),
                    WhatCouldImprove = r.GetString(6),
                    CreatedAt = r.GetDateTime(7)
                });

            _badges.Value = await Db.QueryAsync(app, DbName,
                "SELECT id, hackathon_id, name, description, icon, color, created_at FROM badges",
                r => new Badge
                {
                    Id = Guid.Parse(r.GetString(0)),
                    HackathonId = r.IsDBNull(1) ? null : Guid.Parse(r.GetString(1)),
                    Name = r.GetString(2),
                    Description = r.GetString(3),
                    Icon = r.GetString(4),
                    Color = r.GetString(5),
                    CreatedAt = r.GetDateTime(6)
                });

            _userBadges.Value = await Db.QueryAsync(app, DbName,
                "SELECT user_id, badge_id, awarded_at FROM user_badges",
                r => new UserBadge
                {
                    UserId = Guid.Parse(r.GetString(0)),
                    BadgeId = Guid.Parse(r.GetString(1)),
                    AwardedAt = r.GetDateTime(2)
                });

            _checkins.Value = await Db.QueryAsync(app, DbName,
                "SELECT hackathon_id, user_id, checked_in_at FROM checkins",
                r => new CheckIn
                {
                    HackathonId = Guid.Parse(r.GetString(0)),
                    UserId = Guid.Parse(r.GetString(1)),
                    CheckedInAt = r.GetDateTime(2)
                });

            _adminInvites.Value = await Db.QueryAsync(app, DbName,
                "SELECT identifier, note, created_by, created_at, consumed_at FROM admin_invites ORDER BY created_at DESC",
                r => new AdminInvite
                {
                    Identifier = r.GetString(0),
                    Note = r.GetString(1),
                    CreatedBy = r.IsDBNull(2) ? null : Guid.Parse(r.GetString(2)),
                    CreatedAt = r.GetDateTime(3),
                    ConsumedAt = r.IsDBNull(4) ? null : r.GetDateTime(4)
                });
        }
        catch (Exception ex)
        {
            Log.Instance.Warning($"LoadExtras failed: {ex.Message}");
        }
    }

    private async Task SaveAdminInviteAsync(AdminInvite invite)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO admin_invites (identifier, note, created_by)
            VALUES (@id, @note, @by)
            ON CONFLICT (identifier) DO UPDATE SET note = @note
            """,
            ("@id", invite.Identifier.Trim().ToLowerInvariant()),
            ("@note", invite.Note),
            ("@by", invite.CreatedBy?.ToString()));

        var list = new List<AdminInvite>(_adminInvites.Value);
        var idx = list.FindIndex(x => string.Equals(x.Identifier, invite.Identifier, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0) { list[idx] = invite; } else { list.Insert(0, invite); }
        _adminInvites.Value = list;
    }

    private async Task DeleteAdminInviteAsync(string identifier)
    {
        await Db.ExecuteAsync(app, DbName,
            "DELETE FROM admin_invites WHERE identifier = @id",
            ("@id", identifier.Trim().ToLowerInvariant()));
        _adminInvites.Value = _adminInvites.Value
            .Where(x => !string.Equals(x.Identifier, identifier, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private async Task<bool> ConsumeAdminInviteAsync(string identifier)
    {
        var normalized = identifier.Trim().ToLowerInvariant();
        var match = _adminInvites.Value.FirstOrDefault(i =>
            string.Equals(i.Identifier, normalized, StringComparison.OrdinalIgnoreCase) && i.ConsumedAt == null);
        if (match == null) { return false; }

        await Db.ExecuteAsync(app, DbName,
            "UPDATE admin_invites SET consumed_at = NOW() WHERE identifier = @id",
            ("@id", normalized));

        match.ConsumedAt = DateTimeOffset.UtcNow;
        _adminInvites.Value = [.._adminInvites.Value];
        return true;
    }

    private async Task SaveTeamRatingAsync(TeamMemberRating r)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO team_member_ratings (id, team_id, rater_id, rated_user_id, rating, feedback)
            VALUES (@id, @tid, @rid, @ruid, @rating, @feedback)
            """,
            ("@id", r.Id.ToString()),
            ("@tid", r.TeamId.ToString()),
            ("@rid", r.RaterId.ToString()),
            ("@ruid", r.RatedUserId.ToString()),
            ("@rating", r.Rating),
            ("@feedback", r.Feedback));

        _teamRatings.Value = [.._teamRatings.Value, r];
    }

    private async Task SaveFeedbackAsync(HackathonFeedback f)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO hackathon_feedback (id, hackathon_id, user_id, overall_rating, nps, what_worked, what_could_improve)
            VALUES (@id, @hid, @uid, @rating, @nps, @worked, @improve)
            """,
            ("@id", f.Id.ToString()),
            ("@hid", f.HackathonId.ToString()),
            ("@uid", f.UserId.ToString()),
            ("@rating", f.OverallRating),
            ("@nps", f.Nps),
            ("@worked", f.WhatWorked),
            ("@improve", f.WhatCouldImprove));

        _feedbacks.Value = [.._feedbacks.Value, f];
    }

    private async Task SaveBadgeAsync(Badge b)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO badges (id, hackathon_id, name, description, icon, color)
            VALUES (@id, @hid, @name, @desc, @icon, @color)
            ON CONFLICT (id) DO UPDATE SET name = @name, description = @desc, icon = @icon, color = @color
            """,
            ("@id", b.Id.ToString()),
            ("@hid", b.HackathonId?.ToString()),
            ("@name", b.Name),
            ("@desc", b.Description),
            ("@icon", b.Icon),
            ("@color", b.Color));

        var list = new List<Badge>(_badges.Value);
        var idx = list.FindIndex(x => x.Id == b.Id);
        if (idx >= 0) { list[idx] = b; } else { list.Add(b); }
        _badges.Value = list;
    }

    private async Task AwardBadgeAsync(Guid userId, Guid badgeId)
    {
        await Db.ExecuteAsync(app, DbName,
            "INSERT INTO user_badges (user_id, badge_id) VALUES (@uid, @bid) ON CONFLICT DO NOTHING",
            ("@uid", userId.ToString()), ("@bid", badgeId.ToString()));

        if (!_userBadges.Value.Any(u => u.UserId == userId && u.BadgeId == badgeId))
        {
            _userBadges.Value = [.._userBadges.Value, new UserBadge { UserId = userId, BadgeId = badgeId }];
        }
    }

    private async Task CheckInAsync(Guid hackathonId, Guid userId)
    {
        await Db.ExecuteAsync(app, DbName,
            "INSERT INTO checkins (hackathon_id, user_id) VALUES (@hid, @uid) ON CONFLICT DO NOTHING",
            ("@hid", hackathonId.ToString()), ("@uid", userId.ToString()));

        if (!_checkins.Value.Any(c => c.HackathonId == hackathonId && c.UserId == userId))
        {
            _checkins.Value = [.._checkins.Value, new CheckIn { HackathonId = hackathonId, UserId = userId }];
        }
    }

    private async Task UpdateUserRoleAsync(Guid userId, UserRole role)
    {
        await Db.ExecuteAsync(app, DbName,
            "UPDATE users SET role = @role WHERE id = @id",
            ("@id", userId.ToString()), ("@role", role.ToString()));

        if (_users.Value.TryGetValue(userId, out var u))
        {
            u.Role = role;
            _users.Value = new Dictionary<Guid, VivUser>(_users.Value);
        }
    }
}
