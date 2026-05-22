public partial class VivunityApp
{
    private void RenderOrgTeamsPanel(UIView view, Hackathon hack)
    {
        var teams = _teams.Value.Values.Where(t => t.HackathonId == hack.Id).ToList();

        view.DataTable(
            data: teams,
            columns:
            [
                DataColumn<Team>.Text("Name", t => t.Name),
                DataColumn<Team>.Text("Size", t => $"{_teamMembers.Value.Count(m => m.TeamId == t.Id)}/{t.TargetSize}"),
                DataColumn<Team>.Badge("Status", t => t.Status.ToString(), t => t.Status switch
                {
                    TeamStatus.Forming => "bg-[--bg-warning-secondary] text-[--text-warning-primary]",
                    TeamStatus.Active => "bg-[--bg-success-secondary] text-[--text-success-primary]",
                    TeamStatus.Completed => "bg-[--bg-brand-secondary] text-[--text-brand-primary]",
                    _ => "bg-[--bg-muted] text-[--text-tertiary]"
                }),
                DataColumn<Team>.Text("Seeking", t => t.IsSeekingMembers ? "Yes" : "No"),
            ],
            emptyText: "No teams yet");
    }

    private void RenderOrgSubmissionsPanel(UIView view, Hackathon hack)
    {
        var subs = _submissions.Value.Where(s => s.HackathonId == hack.Id).ToList();

        view.DataTable(
            data: subs,
            columns:
            [
                DataColumn<Submission>.Text("Title", s => s.Title),
                DataColumn<Submission>.Text("Team",
                    s => s.TeamId.HasValue && _teams.Value.TryGetValue(s.TeamId.Value, out var t) ? t.Name : "Individual"),
                DataColumn<Submission>.Badge("Status", s => s.Status.ToString(), s => s.Status switch
                {
                    SubmissionStatus.Draft => "bg-[--bg-muted] text-[--text-tertiary]",
                    SubmissionStatus.Submitted => "bg-[--bg-brand-secondary] text-[--text-brand-primary]",
                    SubmissionStatus.UnderReview => "bg-[--bg-warning-secondary] text-[--text-warning-primary]",
                    SubmissionStatus.Reviewed => "bg-[--bg-success-secondary] text-[--text-success-primary]",
                    _ => "bg-[--bg-muted] text-[--text-tertiary]"
                }),
                DataColumn<Submission>.Date("Submitted", s => s.SubmittedAt)
            ],
            emptyText: "No submissions yet");
    }

    private void RenderOrgJudgingPanel(UIView view, Hackathon hack)
    {
        var criteria = _criteria.Value.Where(c => c.HackathonId == hack.Id).OrderBy(c => c.OrderIndex).ToList();
        var judges = _judges.Value.Where(j => j.HackathonId == hack.Id).ToList();

        view.Column(["gap-4"], content: view =>
        {
            view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-5 gap-3"], content: view =>
            {
                view.Row(["items-center justify-between"], content: view =>
                {
                    view.Text(["text-sm font-semibold"], $"Criteria ({criteria.Count})");
                    view.Button(["text-xs text-[--text-brand-secondary] cursor-pointer"], "+ Add", onClick: async () =>
                    {
                        await SaveCriterionAsync(new JudgingCriterion
                        {
                            HackathonId = hack.Id,
                            Name = "New criterion",
                            Description = "",
                            MaxScore = 10,
                            Weight = 1.0,
                            OrderIndex = criteria.Count
                        });
                    });
                });

                foreach (var c in criteria)
                {
                    view.Row(["items-center gap-2 py-2 border-b border-[--border-tertiary] last:border-0"], content: view =>
                    {
                        view.TextField(["flex-1 px-2 py-1 text-sm border border-[--border-secondary] rounded"],
                            value: c.Name,
                            onValueChange: async v => { c.Name = v; await SaveCriterionAsync(c); });
                        view.Text(["text-xs text-[--text-quaternary]"], $"max {c.MaxScore}");
                        view.Text(["text-xs text-[--text-quaternary]"], $"w {c.Weight:F1}");
                    });
                }

                if (criteria.Count == 0)
                {
                    view.Text(["text-xs text-[--text-tertiary] italic"], "Ask the AI to suggest criteria based on your tracks");
                }
            });

            view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-5 gap-3"], content: view =>
            {
                view.Text(["text-sm font-semibold"], $"Judges ({judges.Count})");
                foreach (var j in judges)
                {
                    view.Row(["items-center justify-between py-1"], content: view =>
                    {
                        view.Text(["text-sm"], string.IsNullOrEmpty(j.Name) ? j.Email : j.Name);
                        view.Box(["px-2 py-0.5 rounded text-xs bg-[--bg-muted] text-[--text-tertiary]"],
                            content: v => v.Text(text: j.Status.ToString()));
                    });
                }
                if (judges.Count == 0)
                {
                    view.Text(["text-xs text-[--text-tertiary] italic"], "No judges assigned yet");
                }
            });
        });
    }

    private void RenderOrgLeaderboardPanel(UIView view, Hackathon hack)
    {
        var rows = ComputeLeaderboard(hack.Id);

        view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-5 gap-2"], content: view =>
        {
            view.Text(["text-sm font-semibold"], "Leaderboard");

            if (rows.Count == 0)
            {
                view.Text(["text-xs text-[--text-tertiary] italic py-4"], "No scored submissions yet");
                return;
            }

            for (var rank = 0; rank < rows.Count; rank++)
            {
                var row = rows[rank];
                var bar = Math.Max(2, (int)row.WeightedScore);
                var color = rank == 0 ? "bg-amber-400" : rank == 1 ? "bg-[--text-quaternary]" : rank == 2 ? "bg-amber-700" : "bg-[--bg-brand-solid]";

                view.Row(["items-center gap-3 py-2 border-b border-[--border-tertiary] last:border-0"], content: view =>
                {
                    view.Text(["text-base font-bold text-[--text-quaternary] w-8 text-center"], $"#{rank + 1}");
                    view.Column(["flex-1 gap-1"], content: view =>
                    {
                        view.Row(["justify-between"], content: view =>
                        {
                            view.Text(["text-sm font-medium"], row.Title);
                            view.Text(["text-sm font-semibold text-[--text-brand-primary]"], $"{row.WeightedScore:F1}");
                        });
                        view.Text(["text-xs text-[--text-tertiary]"], row.TeamName);
                        view.Box(["h-1.5 rounded-full bg-[--bg-muted]"], content: v =>
                        {
                            v.Box([$"h-1.5 rounded-full {color}", $"w-[{bar}%]"]);
                        });
                    });
                });
            }
        });
    }
}
