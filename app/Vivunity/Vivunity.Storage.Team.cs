using Vivunity;
using System.Text.Json;

public partial class VivunityApp
{
    private async Task LoadTeamsAsync()
    {
        var teams = await Db.QueryAsync(app, DbName,
            "SELECT id, name, hackathon_id, description, target_size, is_seeking_members, seeking_roles, status, created_by, created_at FROM teams",
            r => new Team
            {
                Id = Guid.Parse(r.GetString(0)),
                Name = r.GetString(1),
                HackathonId = r.IsDBNull(2) ? null : Guid.Parse(r.GetString(2)),
                Description = r.GetString(3),
                TargetSize = r.GetInt32(4),
                IsSeekingMembers = r.GetBoolean(5),
                SeekingRoles = JsonSerializer.Deserialize<List<string>>(r.GetString(6), _jsonOpts) ?? [],
                Status = Enum.TryParse<TeamStatus>(r.GetString(7), out var s) ? s : TeamStatus.Forming,
                CreatedBy = Guid.Parse(r.GetString(8)),
                CreatedAt = r.GetDateTime(9)
            });
        _teams.Value = teams.ToDictionary(t => t.Id);

        _teamMembers.Value = await Db.QueryAsync(app, DbName,
            "SELECT team_id, user_id, role, is_leader, joined_at FROM team_members",
            r => new TeamMember
            {
                TeamId = Guid.Parse(r.GetString(0)),
                UserId = Guid.Parse(r.GetString(1)),
                Role = r.GetString(2),
                IsLeader = r.GetBoolean(3),
                JoinedAt = r.GetDateTime(4)
            });

        _invitations.Value = await Db.QueryAsync(app, DbName,
            "SELECT id, team_id, inviter_id, invitee_id, status, message, created_at FROM team_invitations",
            r => new TeamInvitation
            {
                Id = Guid.Parse(r.GetString(0)),
                TeamId = Guid.Parse(r.GetString(1)),
                InviterId = Guid.Parse(r.GetString(2)),
                InviteeId = Guid.Parse(r.GetString(3)),
                Status = Enum.TryParse<InvitationStatus>(r.GetString(4), out var s) ? s : InvitationStatus.Pending,
                Message = r.GetString(5),
                CreatedAt = r.GetDateTime(6)
            });
    }

    private async Task SaveTeamAsync(Team t)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO teams (id, name, hackathon_id, description, target_size, is_seeking_members, seeking_roles, status, created_by)
            VALUES (@id, @name, @hid, @desc, @size, @seek, @roles::jsonb, @status, @by)
            ON CONFLICT (id) DO UPDATE SET
                name = @name, description = @desc, target_size = @size,
                is_seeking_members = @seek, seeking_roles = @roles::jsonb, status = @status
            """,
            ("@id", t.Id.ToString()), ("@name", t.Name),
            ("@hid", t.HackathonId?.ToString()), ("@desc", t.Description),
            ("@size", t.TargetSize), ("@seek", t.IsSeekingMembers),
            ("@roles", JsonSerializer.Serialize(t.SeekingRoles, _jsonOpts)),
            ("@status", t.Status.ToString()), ("@by", t.CreatedBy.ToString()));

        var dict = new Dictionary<Guid, Team>(_teams.Value) { [t.Id] = t };
        _teams.Value = dict;
    }

    private async Task DeleteTeamAsync(Guid teamId)
    {
        await Db.ExecuteAsync(app, DbName, "DELETE FROM teams WHERE id = @id", ("@id", teamId.ToString()));
        var dict = new Dictionary<Guid, Team>(_teams.Value);
        dict.Remove(teamId);
        _teams.Value = dict;
    }

    private async Task SaveTeamMemberAsync(TeamMember m)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO team_members (team_id, user_id, role, is_leader)
            VALUES (@tid, @uid, @role, @leader)
            ON CONFLICT (team_id, user_id) DO UPDATE SET role = @role, is_leader = @leader
            """,
            ("@tid", m.TeamId.ToString()), ("@uid", m.UserId.ToString()),
            ("@role", m.Role), ("@leader", m.IsLeader));

        var list = new List<TeamMember>(_teamMembers.Value);
        var idx = list.FindIndex(x => x.TeamId == m.TeamId && x.UserId == m.UserId);
        if (idx >= 0) { list[idx] = m; } else { list.Add(m); }
        _teamMembers.Value = list;
    }

    private async Task RemoveTeamMemberAsync(Guid teamId, Guid userId)
    {
        await Db.ExecuteAsync(app, DbName,
            "DELETE FROM team_members WHERE team_id = @tid AND user_id = @uid",
            ("@tid", teamId.ToString()), ("@uid", userId.ToString()));
        _teamMembers.Value = _teamMembers.Value.Where(m => !(m.TeamId == teamId && m.UserId == userId)).ToList();
    }

    private async Task SaveInvitationAsync(TeamInvitation i)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO team_invitations (id, team_id, inviter_id, invitee_id, status, message)
            VALUES (@id, @tid, @inv, @ite, @status, @msg)
            ON CONFLICT (id) DO UPDATE SET status = @status
            """,
            ("@id", i.Id.ToString()), ("@tid", i.TeamId.ToString()),
            ("@inv", i.InviterId.ToString()), ("@ite", i.InviteeId.ToString()),
            ("@status", i.Status.ToString()), ("@msg", i.Message));

        var list = new List<TeamInvitation>(_invitations.Value);
        var idx = list.FindIndex(x => x.Id == i.Id);
        if (idx >= 0) { list[idx] = i; } else { list.Add(i); }
        _invitations.Value = list;
    }
}
