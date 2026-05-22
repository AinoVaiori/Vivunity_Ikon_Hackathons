using Vivunity;

public partial class VivunityApp
{
    private async Task LoadConversationAsync(Guid partnerId)
    {
        if (_currentUserId.Value is not { } myId) { return; }

        _activeMessages.Value = await Db.QueryAsync(app, DbName,
            "SELECT id, sender_id, recipient_id, content, created_at FROM messages WHERE (sender_id = @a AND recipient_id = @b) OR (sender_id = @b AND recipient_id = @a) ORDER BY created_at ASC",
            [("@a", myId.ToString()), ("@b", partnerId.ToString())],
            r => new DirectMessage
            {
                Id = Guid.Parse(r.GetString(0)),
                SenderId = Guid.Parse(r.GetString(1)),
                RecipientId = Guid.Parse(r.GetString(2)),
                Content = r.GetString(3),
                CreatedAt = r.GetDateTime(4)
            });
    }

    private async Task SaveMessageAsync(DirectMessage msg)
    {
        await Db.ExecuteAsync(app, DbName,
            "INSERT INTO messages (id, sender_id, recipient_id, content) VALUES (@id, @sid, @rid, @content)",
            ("@id", msg.Id.ToString()), ("@sid", msg.SenderId.ToString()),
            ("@rid", msg.RecipientId.ToString()), ("@content", msg.Content));

        _activeMessages.Value = [.._activeMessages.Value, msg];
    }

    private async Task LoadTeamChatAsync(Guid teamId)
    {
        _teamChats.Value = await Db.QueryAsync(app, DbName,
            "SELECT id, team_id, user_id, content, created_at FROM team_chat_messages WHERE team_id = @tid ORDER BY created_at ASC",
            [("@tid", teamId.ToString())],
            r => new TeamChatMessage
            {
                Id = Guid.Parse(r.GetString(0)),
                TeamId = Guid.Parse(r.GetString(1)),
                UserId = r.IsDBNull(2) ? null : Guid.Parse(r.GetString(2)),
                Content = r.GetString(3),
                CreatedAt = r.GetDateTime(4)
            });
    }

    private async Task SaveTeamChatAsync(TeamChatMessage m)
    {
        await Db.ExecuteAsync(app, DbName,
            "INSERT INTO team_chat_messages (id, team_id, user_id, content) VALUES (@id, @tid, @uid, @content)",
            ("@id", m.Id.ToString()), ("@tid", m.TeamId.ToString()),
            ("@uid", m.UserId?.ToString()), ("@content", m.Content));

        _teamChats.Value = [.._teamChats.Value, m];
    }
}
