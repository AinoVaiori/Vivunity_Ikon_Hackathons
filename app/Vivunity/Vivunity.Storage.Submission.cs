using Vivunity;
using System.Text.Json;

public partial class VivunityApp
{
    private async Task LoadSubmissionsAsync()
    {
        _submissions.Value = await Db.QueryAsync(app, DbName,
            "SELECT id, hackathon_id, team_id, user_id, title, description_md, links_json, file_mime, file_name, submission_type, status, submitted_at, created_at FROM submissions",
            r => new Submission
            {
                Id = Guid.Parse(r.GetString(0)),
                HackathonId = Guid.Parse(r.GetString(1)),
                TeamId = r.IsDBNull(2) ? null : Guid.Parse(r.GetString(2)),
                UserId = Guid.Parse(r.GetString(3)),
                Title = r.GetString(4),
                DescriptionMd = r.GetString(5),
                Links = JsonSerializer.Deserialize<List<string>>(r.GetString(6), _jsonOpts) ?? [],
                FileMime = r.IsDBNull(7) ? null : r.GetString(7),
                FileName = r.IsDBNull(8) ? null : r.GetString(8),
                SubmissionType = r.GetString(9),
                Status = Enum.TryParse<SubmissionStatus>(r.GetString(10), out var s) ? s : SubmissionStatus.Draft,
                SubmittedAt = r.IsDBNull(11) ? null : r.GetDateTime(11),
                CreatedAt = r.GetDateTime(12)
            });

        _criteria.Value = await Db.QueryAsync(app, DbName,
            "SELECT id, hackathon_id, name, description, max_score, weight, order_index FROM judging_criteria ORDER BY order_index",
            r => new JudgingCriterion
            {
                Id = Guid.Parse(r.GetString(0)),
                HackathonId = Guid.Parse(r.GetString(1)),
                Name = r.GetString(2),
                Description = r.GetString(3),
                MaxScore = r.GetInt32(4),
                Weight = r.GetDouble(5),
                OrderIndex = r.GetInt32(6)
            });

        _judges.Value = await Db.QueryAsync(app, DbName,
            "SELECT id, hackathon_id, user_id, email, name, status, created_at FROM hackathon_judges",
            r => new HackathonJudge
            {
                Id = Guid.Parse(r.GetString(0)),
                HackathonId = Guid.Parse(r.GetString(1)),
                UserId = r.IsDBNull(2) ? null : Guid.Parse(r.GetString(2)),
                Email = r.GetString(3),
                Name = r.GetString(4),
                Status = Enum.TryParse<InvitationStatus>(r.GetString(5), out var s) ? s : InvitationStatus.Pending,
                CreatedAt = r.GetDateTime(6)
            });

        _scores.Value = await Db.QueryAsync(app, DbName,
            "SELECT submission_id, criteria_id, judge_id, score, comment FROM submission_scores",
            r => new SubmissionScore
            {
                SubmissionId = Guid.Parse(r.GetString(0)),
                CriteriaId = Guid.Parse(r.GetString(1)),
                JudgeId = Guid.Parse(r.GetString(2)),
                Score = r.GetInt32(3),
                Comment = r.GetString(4)
            });
    }

    private async Task SaveSubmissionAsync(Submission s)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO submissions (id, hackathon_id, team_id, user_id, title, description_md, links_json, file, file_mime, file_name, submission_type, status, submitted_at)
            VALUES (@id, @hid, @tid, @uid, @title, @desc, @links::jsonb, @file, @fmime, @fname, @stype, @status, @sat)
            ON CONFLICT (id) DO UPDATE SET
                title = @title, description_md = @desc, links_json = @links::jsonb,
                file = @file, file_mime = @fmime, file_name = @fname,
                submission_type = @stype, status = @status, submitted_at = @sat
            """,
            ("@id", s.Id.ToString()), ("@hid", s.HackathonId.ToString()),
            ("@tid", s.TeamId?.ToString()), ("@uid", s.UserId.ToString()),
            ("@title", s.Title), ("@desc", s.DescriptionMd),
            ("@links", JsonSerializer.Serialize(s.Links, _jsonOpts)),
            ("@file", s.File), ("@fmime", s.FileMime), ("@fname", s.FileName),
            ("@stype", s.SubmissionType), ("@status", s.Status.ToString()),
            ("@sat", (object?)s.SubmittedAt ?? DBNull.Value));

        var list = new List<Submission>(_submissions.Value);
        var idx = list.FindIndex(x => x.Id == s.Id);
        if (idx >= 0) { list[idx] = s; } else { list.Add(s); }
        _submissions.Value = list;
    }

    private async Task SaveCriterionAsync(JudgingCriterion c)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO judging_criteria (id, hackathon_id, name, description, max_score, weight, order_index)
            VALUES (@id, @hid, @name, @desc, @max, @weight, @idx)
            ON CONFLICT (id) DO UPDATE SET name = @name, description = @desc, max_score = @max, weight = @weight, order_index = @idx
            """,
            ("@id", c.Id.ToString()), ("@hid", c.HackathonId.ToString()),
            ("@name", c.Name), ("@desc", c.Description),
            ("@max", c.MaxScore), ("@weight", c.Weight), ("@idx", c.OrderIndex));

        var list = new List<JudgingCriterion>(_criteria.Value);
        var idx2 = list.FindIndex(x => x.Id == c.Id);
        if (idx2 >= 0) { list[idx2] = c; } else { list.Add(c); }
        _criteria.Value = list;
    }

    private async Task SaveJudgeAsync(HackathonJudge j)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO hackathon_judges (id, hackathon_id, user_id, email, name, status)
            VALUES (@id, @hid, @uid, @email, @name, @status)
            ON CONFLICT (id) DO UPDATE SET status = @status
            """,
            ("@id", j.Id.ToString()), ("@hid", j.HackathonId.ToString()),
            ("@uid", j.UserId?.ToString()), ("@email", j.Email),
            ("@name", j.Name), ("@status", j.Status.ToString()));

        var list = new List<HackathonJudge>(_judges.Value);
        var idx = list.FindIndex(x => x.Id == j.Id);
        if (idx >= 0) { list[idx] = j; } else { list.Add(j); }
        _judges.Value = list;
    }

    private async Task SaveScoreAsync(SubmissionScore s)
    {
        await Db.ExecuteAsync(app, DbName, """
            INSERT INTO submission_scores (submission_id, criteria_id, judge_id, score, comment)
            VALUES (@sid, @cid, @jid, @score, @comment)
            ON CONFLICT (submission_id, criteria_id, judge_id) DO UPDATE SET score = @score, comment = @comment
            """,
            ("@sid", s.SubmissionId.ToString()), ("@cid", s.CriteriaId.ToString()),
            ("@jid", s.JudgeId.ToString()), ("@score", s.Score), ("@comment", s.Comment));

        var list = new List<SubmissionScore>(_scores.Value);
        var idx = list.FindIndex(x => x.SubmissionId == s.SubmissionId && x.CriteriaId == s.CriteriaId && x.JudgeId == s.JudgeId);
        if (idx >= 0) { list[idx] = s; } else { list.Add(s); }
        _scores.Value = list;
    }

    private List<LeaderboardRow> ComputeLeaderboard(Guid hackathonId)
    {
        var crits = _criteria.Value.Where(c => c.HackathonId == hackathonId).ToList();
        var subs = _submissions.Value.Where(s => s.HackathonId == hackathonId && s.Status != SubmissionStatus.Draft).ToList();

        if (crits.Count == 0) { return []; }

        var maxWeighted = crits.Sum(c => c.MaxScore * c.Weight);
        var rows = new List<LeaderboardRow>();

        foreach (var sub in subs)
        {
            var subScores = _scores.Value.Where(s => s.SubmissionId == sub.Id).ToList();
            var criteriaScores = new Dictionary<Guid, double>();
            var weightedSum = 0.0;

            foreach (var c in crits)
            {
                var avg = subScores.Where(s => s.CriteriaId == c.Id).Select(s => (double)s.Score).DefaultIfEmpty(0).Average();
                criteriaScores[c.Id] = avg;
                weightedSum += avg * c.Weight;
            }

            var teamName = sub.TeamId.HasValue && _teams.Value.TryGetValue(sub.TeamId.Value, out var t) ? t.Name : "Individual";
            rows.Add(new LeaderboardRow
            {
                SubmissionId = sub.Id,
                Title = sub.Title,
                TeamName = teamName,
                WeightedScore = maxWeighted > 0 ? weightedSum / maxWeighted * 100 : 0,
                CriteriaScores = criteriaScores
            });
        }

        return rows.OrderByDescending(r => r.WeightedScore).ToList();
    }
}
