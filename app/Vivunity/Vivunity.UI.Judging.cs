public partial class VivunityApp
{
    private readonly Reactive<Dictionary<Guid, PreScoreResult>> _preScores = new(new Dictionary<Guid, PreScoreResult>());

    private void RenderJudgingPage(UIView view)
    {
        view.Column(["flex-1 p-8 max-w-[1000px] mx-auto gap-6 w-full"], content: view =>
        {
            view.Column(["gap-1.5"], content: view =>
            {
                view.Text(["text-3xl font-bold tracking-tight text-[--text-primary] font-heading"], "Judging");
                view.Text(["text-sm text-[--text-tertiary]"],
                    "The AI pre-scores each submission. Review its suggestions and adjust where you disagree.");
            });

            if (_activeHackathonId.Value is not { } hackId)
            {
                view.Text(["text-sm text-[--text-tertiary]"], "Select a hackathon to judge");
                return;
            }

            var crits = _criteria.Value.Where(c => c.HackathonId == hackId).OrderBy(c => c.OrderIndex).ToList();
            var submitted = _submissions.Value
                .Where(s => s.HackathonId == hackId && s.Status is SubmissionStatus.Submitted or SubmissionStatus.UnderReview)
                .ToList();

            if (crits.Count == 0)
            {
                view.Box([
                    "bg-[--bg-warning-primary] border border-[--border-warning-subtle] rounded-xl p-5 flex items-start gap-3"
                ], content: v =>
                {
                    v.Icon(["w-5 h-5 text-[--text-warning-primary] shrink-0 mt-0.5"], name: "alert-circle");
                    v.Column(["gap-1"], content: c =>
                    {
                        c.Text(["text-sm font-semibold text-[--text-warning-secondary]"], "No judging criteria yet");
                        c.Text(["text-xs text-[--text-warning-secondary]"], "Ask the organiser AI to suggest criteria based on your tracks.");
                    });
                });
                return;
            }

            foreach (var sub in submitted)
            {
                RenderSubmissionScoreCard(view, sub, crits);
            }

            RenderLeaderboardSection(view, hackId);
        });
    }

    private void RenderSubmissionScoreCard(UIView view, Submission sub, List<JudgingCriterion> crits)
    {
        if (_currentUserId.Value is not { } judgeId) { return; }

        var teamName = sub.TeamId.HasValue && _teams.Value.TryGetValue(sub.TeamId.Value, out var t) ? t.Name : "Individual";
        var preScore = _preScores.Value.GetValueOrDefault(sub.Id);

        view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-5 gap-4"], content: view =>
        {
            view.Row(["items-start justify-between"], content: view =>
            {
                view.Column(["gap-1 flex-1"], content: view =>
                {
                    view.Text(["text-lg font-semibold"], sub.Title);
                    view.Text(["text-xs text-[--text-tertiary]"], $"by {teamName}");
                });
                view.Button([Button.OutlineMd, "text-xs"],
                    preScore != null ? "Re-score with AI" : "Pre-score with AI",
                    onClick: async () =>
                    {
                        _isBusy.Value = true;
                        try
                        {
                            var result = await PreScoreSubmissionAsync(sub, crits);
                            var dict = new Dictionary<Guid, PreScoreResult>(_preScores.Value) { [sub.Id] = result };
                            _preScores.Value = dict;
                        }
                        finally
                        {
                            _isBusy.Value = false;
                        }
                    });
            });

            if (!string.IsNullOrEmpty(sub.DescriptionMd))
            {
                view.Text(["text-sm text-[--text-tertiary] leading-relaxed"], sub.DescriptionMd);
            }

            if (preScore != null && !string.IsNullOrEmpty(preScore.OverallSummary))
            {
                view.Box(["bg-[--bg-brand-primary] rounded-lg p-3 border-l-4 border-[--border-brand]"], content: v =>
                {
                    v.Row(["items-center gap-2 mb-1"], content: r =>
                    {
                        r.Icon(["w-3 h-3 text-[--text-brand-secondary]"], name: "sparkles");
                        r.Text(["text-xs font-semibold text-[--text-brand-primary]"], "AI SUMMARY");
                    });
                    v.Text(["text-sm text-[--text-secondary]"], preScore.OverallSummary);
                });
            }

            view.Column(["gap-3 pt-2 border-t border-[--border-tertiary]"], content: view =>
            {
                foreach (var crit in crits)
                {
                    var existing = _scores.Value.FirstOrDefault(s =>
                        s.SubmissionId == sub.Id && s.CriteriaId == crit.Id && s.JudgeId == judgeId);
                    var currentScore = existing?.Score ?? 0;
                    var aiScore = preScore?.Scores.FirstOrDefault(x => x.CriteriaId == crit.Id);

                    view.Column(["gap-2"], content: view =>
                    {
                        view.Row(["items-center justify-between"], content: view =>
                        {
                            view.Text(["text-sm font-medium"], crit.Name);
                            view.Row(["items-center gap-2"], content: r =>
                            {
                                if (aiScore != null)
                                {
                                    r.Box(["px-2 py-0.5 rounded bg-[--bg-brand-primary] border border-[--border-brand-secondary] text-xs font-medium text-[--text-brand-primary] cursor-pointer hover:bg-[--bg-brand-secondary]"],
                                        onClick: async () =>
                                        {
                                            await SaveScoreAsync(new SubmissionScore
                                            {
                                                SubmissionId = sub.Id,
                                                CriteriaId = crit.Id,
                                                JudgeId = judgeId,
                                                Score = aiScore.Score,
                                                Comment = aiScore.Rationale
                                            });
                                        },
                                        content: v => v.Text(text: $"AI: {aiScore.Score}/{crit.MaxScore}"));
                                }
                                r.Text(["text-sm font-semibold text-[--text-secondary]"], $"You: {currentScore}/{crit.MaxScore}");
                            });
                        });

                        if (aiScore != null && !string.IsNullOrEmpty(aiScore.Rationale))
                        {
                            view.Text(["text-xs text-[--text-tertiary] italic"], aiScore.Rationale);
                        }

                        view.Row(["gap-1"], content: view =>
                        {
                            for (var i = 0; i <= crit.MaxScore; i++)
                            {
                                var v = i;
                                var active = v == currentScore;
                                var style = active
                                    ? "w-7 h-7 rounded bg-[--bg-brand-solid] text-white text-xs flex items-center justify-center cursor-pointer font-semibold"
                                    : "w-7 h-7 rounded bg-[--bg-muted] text-[--text-tertiary] text-xs flex items-center justify-center cursor-pointer hover:bg-[--bg-brand-secondary]";
                                view.Box([style], onClick: async () =>
                                {
                                    await SaveScoreAsync(new SubmissionScore
                                    {
                                        SubmissionId = sub.Id,
                                        CriteriaId = crit.Id,
                                        JudgeId = judgeId,
                                        Score = v,
                                        Comment = existing?.Comment ?? ""
                                    });
                                }, content: b => b.Text(text: v.ToString()));
                            }
                        });
                    });
                }
            });
        });
    }

    private void RenderLeaderboardSection(UIView view, Guid hackId)
    {
        var rows = ComputeLeaderboard(hackId);

        view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-5 gap-2"], content: view =>
        {
            view.Text(["text-lg font-semibold"], "Live leaderboard");

            if (rows.Count == 0)
            {
                view.Text(["text-sm text-[--text-tertiary] italic py-4"], "No scored submissions yet");
                return;
            }

            for (var rank = 0; rank < rows.Count; rank++)
            {
                var row = rows[rank];
                var bar = Math.Max(2, (int)row.WeightedScore);
                var color = rank == 0 ? "bg-amber-400" : rank == 1 ? "bg-[--text-quaternary]" : "bg-[--bg-brand-solid]";

                view.Row(["items-center gap-3 py-2 border-b border-[--border-tertiary] last:border-0"], content: view =>
                {
                    view.Text(["text-lg font-bold text-[--text-quaternary] w-10 text-center"], $"#{rank + 1}");
                    view.Column(["flex-1 gap-1"], content: view =>
                    {
                        view.Row(["justify-between"], content: v =>
                        {
                            v.Text(["text-sm font-medium"], row.Title);
                            v.Text(["text-sm font-semibold text-[--text-brand-primary]"], $"{row.WeightedScore:F1}");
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
