using Vivunity;
using System.Text.Json;

public partial class VivunityApp
{
    private async Task LoadHackathonsAsync()
    {
        var hacks = await Db.QueryAsync(app, DbName,
            "SELECT id, name, slug, tagline, start_date, end_date, location, logo, logo_mime, primary_color, min_team_size, max_team_size, is_active, status, content_json, created_at FROM hackathons",
            r => new Hackathon
            {
                Id = Guid.Parse(r.GetString(0)),
                Name = r.GetString(1),
                Slug = r.GetString(2),
                TagLine = r.GetString(3),
                StartDate = r.GetDateTime(4),
                EndDate = r.GetDateTime(5),
                Location = r.GetString(6),
                Logo = r.IsDBNull(7) ? null : (byte[])r.GetValue(7),
                LogoMime = r.IsDBNull(8) ? null : r.GetString(8),
                PrimaryColor = r.GetString(9),
                MinTeamSize = r.GetInt32(10),
                MaxTeamSize = r.GetInt32(11),
                IsActive = r.GetBoolean(12),
                Status = r.GetString(13),
                Content = JsonSerializer.Deserialize<HackathonContent>(r.GetString(14), _jsonOpts) ?? new(),
                CreatedAt = r.GetDateTime(15)
            });
        _hackathons.Value = hacks.ToDictionary(h => h.Id);

        _organisers.Value = await Db.QueryAsync(app, DbName,
            "SELECT user_id, hackathon_id FROM hackathon_organisers",
            r => (UserId: Guid.Parse(r.GetString(0)), HackathonId: Guid.Parse(r.GetString(1))));

        _participantApps.Value = await Db.QueryAsync(app, DbName,
            "SELECT id, user_id, hackathon_id, status, created_at FROM participant_applications",
            r => new ParticipantApplication
            {
                Id = Guid.Parse(r.GetString(0)),
                UserId = Guid.Parse(r.GetString(1)),
                HackathonId = Guid.Parse(r.GetString(2)),
                Status = Enum.TryParse<ApplicationStatus>(r.GetString(3), out var s) ? s : ApplicationStatus.Pending,
                CreatedAt = r.GetDateTime(4)
            });
    }

    private async Task SaveHackathonAsync(Hackathon h)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO hackathons (id, name, slug, tagline, start_date, end_date, location, logo, logo_mime, primary_color, min_team_size, max_team_size, is_active, status, content_json)
            VALUES (@id, @name, @slug, @tl, @sd, @ed, @loc, @logo, @lmime, @pc, @min, @max, @act, @status, @content::jsonb)
            ON CONFLICT (id) DO UPDATE SET
                name = @name, slug = @slug, tagline = @tl, start_date = @sd, end_date = @ed,
                location = @loc, logo = @logo, logo_mime = @lmime, primary_color = @pc,
                min_team_size = @min, max_team_size = @max, is_active = @act,
                status = @status, content_json = @content::jsonb
            """,
            ("@id", h.Id.ToString()), ("@name", h.Name), ("@slug", h.Slug),
            ("@tl", h.TagLine), ("@sd", h.StartDate), ("@ed", h.EndDate),
            ("@loc", h.Location), ("@logo", h.Logo), ("@lmime", h.LogoMime),
            ("@pc", h.PrimaryColor), ("@min", h.MinTeamSize), ("@max", h.MaxTeamSize),
            ("@act", h.IsActive), ("@status", h.Status),
            ("@content", JsonSerializer.Serialize(h.Content, _jsonOpts)));

        var dict = new Dictionary<Guid, Hackathon>(_hackathons.Value) { [h.Id] = h };
        _hackathons.Value = dict;
    }

    private async Task SaveOrganiserAsync(Guid userId, Guid hackathonId)
    {
        await Db.ExecuteAsync(app, DbName,
            "INSERT INTO hackathon_organisers (user_id, hackathon_id) VALUES (@uid, @hid) ON CONFLICT DO NOTHING",
            ("@uid", userId.ToString()), ("@hid", hackathonId.ToString()));

        _organisers.Value = [.._organisers.Value, (userId, hackathonId)];
    }

    private async Task SaveParticipantAppAsync(ParticipantApplication a)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO participant_applications (id, user_id, hackathon_id, status)
            VALUES (@id, @uid, @hid, @status)
            ON CONFLICT (id) DO UPDATE SET status = @status
            """,
            ("@id", a.Id.ToString()), ("@uid", a.UserId.ToString()),
            ("@hid", a.HackathonId.ToString()), ("@status", a.Status.ToString()));

        var list = new List<ParticipantApplication>(_participantApps.Value);
        var idx = list.FindIndex(x => x.Id == a.Id);
        if (idx >= 0) { list[idx] = a; } else { list.Add(a); }
        _participantApps.Value = list;
    }

    private async Task LoadOrganiserChatAsync(Guid hackathonId)
    {
        _organiserChats.Value = await Db.QueryAsync(app, DbName,
            "SELECT id, hackathon_id, role, content, created_at FROM organiser_chat_messages WHERE hackathon_id = @hid ORDER BY created_at ASC",
            [("@hid", hackathonId.ToString())],
            r => new OrganiserChatMessage
            {
                Id = Guid.Parse(r.GetString(0)),
                HackathonId = Guid.Parse(r.GetString(1)),
                Role = r.GetString(2),
                Content = r.GetString(3),
                CreatedAt = r.GetDateTime(4)
            });
    }

    private async Task SaveOrganiserChatAsync(OrganiserChatMessage m)
    {
        await Db.ExecuteAsync(app, DbName,
            "INSERT INTO organiser_chat_messages (id, hackathon_id, role, content) VALUES (@id, @hid, @role, @content)",
            ("@id", m.Id.ToString()), ("@hid", m.HackathonId.ToString()),
            ("@role", m.Role), ("@content", m.Content));

        _organiserChats.Value = [.._organiserChats.Value, m];
    }
}
