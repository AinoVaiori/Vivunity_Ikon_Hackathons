public partial class VivunityApp
{
    private void RenderTeamRoomPage(UIView view)
    {
        if (_activeTeamId.Value is not { } teamId || !_teams.Value.TryGetValue(teamId, out var team))
        {
            view.Column(["flex-1 p-8"], content: view =>
            {
                view.Text(["text-sm text-[--text-tertiary]"], "No team selected");
                view.Box([
                    "inline-flex items-center gap-2 px-4 py-2 rounded-lg cursor-pointer mt-3 w-fit",
                    "bg-[--bg-card] border border-[--border-secondary] text-sm text-[--text-secondary] hover:bg-[--bg-secondary]"
                ], onClick: async () => { NavigateTo(VivPage.Dashboard); },
                    content: v => v.Text(text: "\u2190 Back to dashboard"));
            });
            return;
        }

        var members = _teamMembers.Value.Where(m => m.TeamId == team.Id).ToList();

        view.Row(["flex-1 min-h-screen bg-[--bg-secondary]"], content: view =>
        {
            RenderTeamSidebar(view, team, members);
            RenderTeamChatArea(view, team);
        });
    }

    private void RenderTeamSidebar(UIView view, Team team, List<TeamMember> members)
    {
        view.Column([
            "w-80 min-h-screen bg-[--bg-card] border-r border-[--border-secondary] shrink-0",
            "p-6 gap-6 overflow-auto"
        ], content: view =>
        {
            view.Column(["gap-2"], content: view =>
            {
                view.Row(["items-center justify-between"], content: view =>
                {
                    view.Text(["text-xl font-bold tracking-tight text-[--text-primary] font-heading"], team.Name);
                    view.Box([
                        "px-2 py-0.5 rounded-md text-[10px] font-semibold uppercase tracking-wider",
                        team.Status switch
                        {
                            TeamStatus.Forming => "bg-[--bg-warning-primary] text-[--text-warning-primary] border border-[--border-warning-subtle]",
                            TeamStatus.Active => "bg-[--bg-success-primary] text-[--text-success-primary] border border-[--border-success-subtle]",
                            TeamStatus.Completed => "bg-[--bg-brand-primary] text-[--text-brand-primary] border border-[--border-brand-secondary]",
                            _ => "bg-[--bg-muted] text-[--text-tertiary] border border-[--border-secondary]"
                        }
                    ], content: v => v.Text(text: team.Status.ToString()));
                });

                if (!string.IsNullOrEmpty(team.Description))
                {
                    view.Text(["text-xs text-[--text-tertiary] leading-relaxed"], team.Description);
                }
            });

            view.Column(["gap-3"], content: view =>
            {
                view.Row(["items-center justify-between"], content: v =>
                {
                    v.Text(["text-[10px] font-semibold uppercase tracking-wider text-[--text-tertiary]"], "Members");
                    v.Text(["text-[10px] font-mono tabular-nums text-[--text-quaternary]"], $"{members.Count}/{team.TargetSize}");
                });

                view.Column(["gap-2"], content: view =>
                {
                    foreach (var m in members)
                    {
                        if (!_users.Value.TryGetValue(m.UserId, out var u)) { continue; }
                        view.Row([
                            "items-center gap-2.5 px-2 py-2 rounded-lg",
                            "hover:bg-[--bg-secondary] transition-colors"
                        ], content: view =>
                        {
                            view.Box([
                                "w-8 h-8 rounded-full flex items-center justify-center text-xs font-bold text-white shrink-0",
                                "bg-gradient-to-br from-[--brand-400] to-[--brand-600]",
                                "ring-2 ring-white shadow-sm"
                            ], content: v => v.Text(text: u.DisplayName.Length > 0 ? u.DisplayName[..1].ToUpper() : "?"));

                            view.Column(["gap-0 flex-1 min-w-0"], content: v =>
                            {
                                v.Row(["items-center gap-1"], content: r =>
                                {
                                    r.Text(["text-sm font-semibold text-[--text-primary] truncate"], u.DisplayName);
                                    if (m.IsLeader)
                                    {
                                        r.Icon(["w-3 h-3 text-amber-500"], name: "crown");
                                    }
                                });
                                if (!string.IsNullOrEmpty(m.Role))
                                {
                                    v.Text(["text-[11px] text-[--text-tertiary] truncate"], m.Role);
                                }
                            });
                        });
                    }
                });
            });

            view.Column([
                "gap-3 pt-4 border-t border-[--border-tertiary]"
            ], content: view =>
            {
                view.Text(["text-[10px] font-semibold uppercase tracking-wider text-[--text-tertiary]"], "Settings");

                view.Box([
                    "flex items-center gap-3 px-3 py-2.5 rounded-xl cursor-pointer",
                    team.IsSeekingMembers
                        ? "bg-[--bg-success-primary] border border-[--border-success-subtle]"
                        : "bg-[--bg-secondary] border border-[--border-secondary]",
                    "transition-colors"
                ], onClick: async () =>
                {
                    team.IsSeekingMembers = !team.IsSeekingMembers;
                    await SaveTeamAsync(team);
                }, content: v =>
                {
                    v.Box([
                        "w-8 h-4 rounded-full relative transition-colors shrink-0",
                        team.IsSeekingMembers ? "bg-emerald-500" : "bg-[--bg-quaternary]"
                    ], content: b =>
                    {
                        b.Box([
                            "absolute top-0.5 w-3 h-3 rounded-full bg-[--bg-card] shadow-sm transition-transform",
                            team.IsSeekingMembers ? "translate-x-4" : "translate-x-0.5"
                        ]);
                    });
                    v.Text([
                        "text-xs font-medium",
                        team.IsSeekingMembers ? "text-[--text-success-primary]" : "text-[--text-tertiary]"
                    ], "Seeking members");
                });
            });

            if (team.Status is TeamStatus.Completed or TeamStatus.WrappedUp)
            {
                RenderTeammateRatingSection(view, team, members);
            }
        });
    }

    private readonly ClientReactive<Dictionary<Guid, int>> _pendingRatings = new(new Dictionary<Guid, int>());

    private void RenderTeammateRatingSection(UIView view, Team team, List<TeamMember> members)
    {
        if (_currentUserId.Value is not { } myId) { return; }

        var ratedBySet = _teamRatings.Value
            .Where(r => r.TeamId == team.Id && r.RaterId == myId)
            .Select(r => r.RatedUserId)
            .ToHashSet();

        var teammates = members.Where(m => m.UserId != myId).ToList();

        view.Column([
            "gap-3 pt-4 border-t border-[--border-tertiary]"
        ], content: view =>
        {
            view.Text(["text-[10px] font-semibold uppercase tracking-wider text-[--text-tertiary]"],
                "Rate your teammates");

            foreach (var m in teammates)
            {
                if (!_users.Value.TryGetValue(m.UserId, out var u)) { continue; }
                var alreadyRated = ratedBySet.Contains(m.UserId);
                var pending = _pendingRatings.Value.GetValueOrDefault(m.UserId);

                view.Column([
                    "gap-1.5 p-3 rounded-lg bg-[--bg-secondary] border border-[--border-tertiary]"
                ], content: view =>
                {
                    view.Row(["items-center justify-between"], content: v =>
                    {
                        v.Text(["text-sm font-medium text-[--text-primary]"], u.DisplayName);
                        if (alreadyRated)
                        {
                            v.Text(["text-[10px] text-[--text-success-primary]"], "\u2713 rated");
                        }
                    });

                    if (!alreadyRated)
                    {
                        view.Row(["gap-1"], content: view =>
                        {
                            for (var i = 1; i <= 5; i++)
                            {
                                var stars = i;
                                var active = stars <= pending;
                                var style = active
                                    ? "w-6 h-6 rounded flex items-center justify-center cursor-pointer bg-amber-100 text-[--text-warning-primary]"
                                    : "w-6 h-6 rounded flex items-center justify-center cursor-pointer bg-[--bg-muted] text-[--text-quaternary] hover:bg-[--bg-secondary-hover]";
                                var memberId = m.UserId;
                                view.Box([style], onClick: async () =>
                                {
                                    var dict = new Dictionary<Guid, int>(_pendingRatings.Value) { [memberId] = stars };
                                    _pendingRatings.Value = dict;
                                }, content: b => b.Icon(["w-3 h-3"], name: "star"));
                            }
                        });

                        if (pending > 0)
                        {
                            view.Button([Button.PrimaryMd, "text-[11px] px-2 py-1 w-fit mt-1"], "Submit",
                                onClick: async () =>
                                {
                                    await SaveTeamRatingAsync(new TeamMemberRating
                                    {
                                        TeamId = team.Id,
                                        RaterId = myId,
                                        RatedUserId = m.UserId,
                                        Rating = pending
                                    });
                                    var dict = new Dictionary<Guid, int>(_pendingRatings.Value);
                                    dict.Remove(m.UserId);
                                    _pendingRatings.Value = dict;
                                });
                        }
                    }
                });
            }
        });
    }

    private void RenderTeamChatArea(UIView view, Team team)
    {
        view.Column(["flex-1 bg-[--bg-secondary]"], content: view =>
        {
            view.Row([
                "px-6 py-4 bg-[--bg-card] border-b border-[--border-secondary] items-center gap-3"
            ], content: view =>
            {
                view.Box([
                    "w-8 h-8 rounded-lg flex items-center justify-center shrink-0",
                    "bg-gradient-to-br from-[--bg-brand-secondary] to-[--bg-brand-hover]"
                ], content: v => v.Icon(["w-4 h-4 text-[--text-brand-primary]"], name: "sparkles"));

                view.Column(["gap-0"], content: v =>
                {
                    v.Text(["text-sm font-semibold text-[--text-primary]"], "Team room");
                    v.Text(["text-[11px] text-[--text-tertiary]"], "Chat with your team and the AI assistant");
                });
            });

            view.Column(["flex-1 overflow-auto px-6 py-6 gap-4 max-w-[820px] mx-auto w-full"], content: view =>
            {
                if (_teamChats.Value.Count == 0)
                {
                    RenderTeamChatEmpty(view);
                }

                foreach (var msg in _teamChats.Value)
                {
                    RenderTeamChatMessage(view, msg);
                }

                if (_isBusy.Value)
                {
                    view.Row(["items-center gap-2"], content: view =>
                    {
                        view.Box(["w-1.5 h-1.5 rounded-full bg-[--bg-brand-solid] animate-pulse"]);
                        view.Box(["w-1.5 h-1.5 rounded-full bg-[--bg-brand-solid] animate-pulse [animation-delay:150ms]"]);
                        view.Box(["w-1.5 h-1.5 rounded-full bg-[--bg-brand-solid] animate-pulse [animation-delay:300ms]"]);
                        view.Text(["text-xs text-[--text-tertiary] ml-1"], "AI thinking");
                    });
                }
            });

            view.Box(["px-6 py-4 bg-[--bg-card] border-t border-[--border-secondary]"], content: view =>
            {
                view.Box([
                    "max-w-[820px] mx-auto flex items-center gap-2 px-3 py-2.5 rounded-xl",
                    "border border-[--border-secondary] bg-[--bg-background]",
                    "focus-within:border-[--border-brand] focus-within:bg-[--bg-card] focus-within:shadow-[0_0_0_3px_var(--brand-100)]",
                    "transition-all"
                ], content: view =>
                {
                    view.Icon(["w-4 h-4 text-[--text-quaternary]"], name: "send");
                    view.TextField(
                        ["flex-1 text-sm bg-transparent outline-none border-none"],
                        value: _teamChatInput.Value,
                        placeholder: "Message your team or ask the AI\u2026",
                        disabled: _isBusy.Value,
                        onValueChange: async v => { _teamChatInput.Value = v; },
                        onSubmit: async submitted =>
                        {
                            // Read the submitted value directly: clearOnSubmit
                            // fires a trailing onValueChange("") that races with
                            // onSubmit, so _teamChatInput.Value can already be
                            // empty here.
                            var text = (submitted ?? "").Trim();
                            if (string.IsNullOrEmpty(text)) { return; }
                            _teamChatInput.Value = "";
                            await SendTeamChatAsync(team.Id, text);
                        });
                });
            });
        });
    }

    private void RenderTeamChatEmpty(UIView view)
    {
        view.Column(["items-center gap-4 py-16 text-center"], content: view =>
        {
            view.Box([
                "w-16 h-16 rounded-2xl flex items-center justify-center",
                "bg-gradient-to-br from-[--bg-brand-secondary] to-[--bg-brand-hover]",
                "shadow-[0_8px_24px_-6px_rgba(126,86,216,0.3)]"
            ], content: v => v.Icon(["w-8 h-8 text-[--text-brand-primary]"], name: "sparkles"));

            view.Column(["gap-1"], content: view =>
            {
                view.Text(["text-lg font-semibold text-[--text-primary]"], "Your team AI assistant");
                view.Text([
                    "text-sm text-[--text-tertiary] max-w-[420px] leading-relaxed"
                ], "Ask me to break down tasks, draft your submission, set deadlines, or help resolve scope decisions.");
            });
        });
    }

    private void RenderTeamChatMessage(UIView view, TeamChatMessage msg)
    {
        var isAi = msg.UserId == null;
        var senderName = isAi
            ? "AI Assistant"
            : (_users.Value.TryGetValue(msg.UserId!.Value, out var u) ? u.DisplayName : "User");

        if (isAi)
        {
            view.Row(["items-start gap-3"], content: view =>
            {
                view.Box([
                    "w-8 h-8 rounded-lg flex items-center justify-center shrink-0 mt-0.5",
                    "bg-gradient-to-br from-[--brand-500] to-[--brand-700]",
                    "shadow-[0_4px_12px_-2px_rgba(126,86,216,0.4)]"
                ], content: v => v.Icon(["w-4 h-4 text-white"], name: "sparkles"));

                view.Column(["flex-1 gap-1"], content: view =>
                {
                    view.Row(["items-center gap-2"], content: v =>
                    {
                        v.Text(["text-xs font-semibold text-[--text-brand-primary]"], senderName);
                        v.Text(["text-[10px] text-[--text-quaternary] font-mono tabular-nums"], msg.CreatedAt.ToString("HH:mm"));
                    });
                    view.Box([
                        "bg-[--bg-card] rounded-xl rounded-tl-sm px-4 py-3",
                        "border border-[--border-brand-secondary] shadow-[0_1px_3px_rgba(0,0,0,0.04)]"
                    ], content: v => v.Text([
                        "text-sm text-[--text-secondary] leading-relaxed whitespace-pre-wrap"
                    ], msg.Content));
                });
            });
        }
        else
        {
            view.Row(["items-start gap-3"], content: view =>
            {
                view.Box([
                    "w-8 h-8 rounded-full flex items-center justify-center shrink-0 mt-0.5 text-xs font-bold text-white",
                    "bg-gradient-to-br from-[--neutral-400] to-[--neutral-600]"
                ], content: v => v.Text(text: senderName.Length > 0 ? senderName[..1].ToUpper() : "?"));

                view.Column(["flex-1 gap-1"], content: view =>
                {
                    view.Row(["items-center gap-2"], content: v =>
                    {
                        v.Text(["text-xs font-semibold text-[--text-primary]"], senderName);
                        v.Text(["text-[10px] text-[--text-quaternary] font-mono tabular-nums"], msg.CreatedAt.ToString("HH:mm"));
                    });
                    view.Box([
                        "bg-[--bg-muted] rounded-xl rounded-tl-sm px-4 py-3"
                    ], content: v => v.Text([
                        "text-sm text-[--text-secondary] leading-relaxed whitespace-pre-wrap"
                    ], msg.Content));
                });
            });
        }
    }
}
