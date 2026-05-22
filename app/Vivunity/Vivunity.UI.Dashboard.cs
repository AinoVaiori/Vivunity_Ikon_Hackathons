public partial class VivunityApp
{
    private readonly ClientReactive<int> _fbRating = new(5);
    private readonly ClientReactive<int> _fbNps = new(8);
    private readonly ClientReactive<string> _fbWorked = new("");
    private readonly ClientReactive<string> _fbImprove = new("");

    private void RenderDashboardPage(UIView view)
    {
        view.Column([
            "flex-1 p-8 max-w-[960px] mx-auto gap-6 w-full"
        ], content: view =>
        {
            view.Column(["gap-1.5"], content: view =>
            {
                view.Text(["text-3xl font-bold tracking-tight text-[--text-primary] font-heading"], "Dashboard");
                view.Text(["text-sm text-[--text-tertiary]"],
                    CurrentUser is { } u ? $"Welcome back, {u.DisplayName}" : "Your activity at a glance");
            });

            if (_currentUserId.Value is not { } uid)
            {
                view.Text(["text-sm text-[--text-tertiary]"], "Sign in to see your dashboard");
                return;
            }

            var myTeams = _teamMembers.Value
                .Where(m => m.UserId == uid)
                .Select(m => _teams.Value.GetValueOrDefault(m.TeamId))
                .OfType<Team>()
                .ToList();

            var mySubmissions = _submissions.Value.Where(s => s.UserId == uid).ToList();

            view.Box(["grid grid-cols-1 md:grid-cols-3 gap-4"], content: view =>
            {
                StatCard(view, "users-round", "Teams", myTeams.Count, "text-[--text-brand-primary]", "bg-[--bg-brand-primary]");
                StatCard(view, "file-text", "Submissions", mySubmissions.Count, "text-[--text-success-primary]", "bg-emerald-50");
                StatCard(view, "heart-handshake", "Matches", _matches.Value.Count, "text-[--text-warning-primary]", "bg-amber-50");
            });

            if (myTeams.Count > 0)
            {
                view.Column([
                    "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-4 shadow-sm"
                ], content: view =>
                {
                    view.Row(["items-center gap-2"], content: v =>
                    {
                        v.Icon(["w-4 h-4 text-[--text-brand-secondary]"], name: "users-round");
                        v.Text(["text-base font-semibold text-[--text-primary]"], "My teams");
                    });

                    view.Column(["gap-2"], content: view =>
                    {
                        foreach (var team in myTeams)
                        {
                            view.Box([
                                "group flex flex-row items-center gap-3 p-3 rounded-xl cursor-pointer",
                                "hover:bg-[--bg-secondary] transition-colors"
                            ], onClick: async () =>
                            {
                                _activeTeamId.Value = team.Id;
                                await LoadTeamChatAsync(team.Id);
                                NavigateTo(VivPage.TeamRoom);
                            }, content: view =>
                            {
                                view.Box([
                                    "w-10 h-10 rounded-xl flex items-center justify-center shrink-0",
                                    "bg-gradient-to-br from-[--bg-brand-secondary] to-[--bg-brand-hover]"
                                ], content: v => v.Icon(["w-4 h-4 text-[--text-brand-primary]"], name: "users-round"));

                                view.Column(["flex-1 gap-0.5"], content: v =>
                                {
                                    v.Text(["text-sm font-semibold text-[--text-primary]"], team.Name);
                                    v.Text(["text-xs text-[--text-tertiary]"], team.Status.ToString());
                                });

                                view.Icon(["w-4 h-4 text-[--text-quaternary] group-hover:text-[--text-brand-secondary] group-hover:translate-x-0.5 transition-all"],
                                    name: "arrow-right");
                            });
                        }
                    });
                });
            }

            if (mySubmissions.Count > 0)
            {
                view.Column([
                    "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-4 shadow-sm"
                ], content: view =>
                {
                    view.Row(["items-center gap-2"], content: v =>
                    {
                        v.Icon(["w-4 h-4 text-[--text-success-primary]"], name: "file-text");
                        v.Text(["text-base font-semibold text-[--text-primary]"], "My submissions");
                    });

                    view.Column(["gap-2"], content: view =>
                    {
                        foreach (var sub in mySubmissions)
                        {
                            var statusStyle = sub.Status switch
                            {
                                SubmissionStatus.Draft => "bg-[--bg-muted] text-[--text-tertiary]",
                                SubmissionStatus.Submitted => "bg-[--bg-brand-primary] text-[--text-brand-primary]",
                                SubmissionStatus.UnderReview => "bg-[--bg-warning-primary] text-[--text-warning-primary]",
                                SubmissionStatus.Reviewed => "bg-[--bg-success-primary] text-[--text-success-primary]",
                                _ => "bg-[--bg-muted] text-[--text-tertiary]"
                            };

                            view.Row(["items-center justify-between p-3 rounded-xl hover:bg-[--bg-secondary]"], content: view =>
                            {
                                view.Column(["gap-0.5 flex-1 min-w-0"], content: v =>
                                {
                                    v.Text(["text-sm font-semibold text-[--text-primary] truncate"], sub.Title);
                                    v.Text(["text-[11px] text-[--text-tertiary]"], sub.CreatedAt.ToString("MMM dd, yyyy"));
                                });
                                view.Box([$"px-2 py-0.5 rounded-md text-[10px] font-semibold uppercase tracking-wider {statusStyle}"],
                                    content: v => v.Text(text: sub.Status.ToString()));
                            });
                        }
                    });
                });
            }

            RenderMyBadgesSection(view, uid);
            RenderFeedbackPromptSection(view, uid);

            if (myTeams.Count == 0 && mySubmissions.Count == 0)
            {
                view.Column([
                    "bg-[--bg-card] border border-dashed border-[--border-secondary] rounded-2xl py-16 items-center gap-3"
                ], content: view =>
                {
                    view.Box([
                        "w-14 h-14 rounded-full flex items-center justify-center",
                        "bg-[--bg-brand-primary] border border-[--border-brand-secondary]"
                    ], content: v => v.Icon(["w-6 h-6 text-[--text-brand-secondary]"], name: "rocket"));

                    view.Text(["text-base font-semibold text-[--text-secondary]"], "Ready to get started?");
                    view.Text(["text-sm text-[--text-tertiary] max-w-[400px] text-center"],
                        "Write your profile, find matches, join a hackathon.");

                    view.Row(["gap-2 mt-2"], content: view =>
                    {
                        view.Box([
                            "inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg cursor-pointer",
                            "bg-[--bg-brand-solid] hover:bg-[--bg-brand-solid-hover] text-white text-xs font-semibold shadow-sm"
                        ], onClick: async () => { NavigateTo(VivPage.Profile); },
                            content: v => v.Text(text: "Write profile"));
                        view.Box([
                            "inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg cursor-pointer",
                            "bg-[--bg-card] border border-[--border-secondary] text-[--text-secondary] text-xs font-semibold"
                        ], onClick: async () => { NavigateTo(VivPage.Hackathons); },
                            content: v => v.Text(text: "Browse hackathons"));
                    });
                });
            }
        });
    }

    private void RenderMyBadgesSection(UIView view, Guid uid)
    {
        var myBadgeIds = _userBadges.Value.Where(ub => ub.UserId == uid).Select(ub => ub.BadgeId).ToHashSet();
        var myBadges = _badges.Value.Where(b => myBadgeIds.Contains(b.Id)).ToList();

        if (myBadges.Count == 0) { return; }

        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-4 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center gap-2"], content: v =>
            {
                v.Icon(["w-4 h-4 text-amber-500"], name: "award");
                v.Text(["text-base font-semibold text-[--text-primary]"], $"My badges ({myBadges.Count})");
            });

            view.Box(["grid grid-cols-2 md:grid-cols-4 gap-3"], content: view =>
            {
                foreach (var b in myBadges)
                {
                    view.Column([
                        "p-3 rounded-xl bg-[--bg-secondary] border border-[--border-tertiary] gap-2 items-center text-center"
                    ], content: view =>
                    {
                        view.Box([
                            "w-10 h-10 rounded-full flex items-center justify-center",
                            $"bg-{b.Color}-100 text-{b.Color}-600"
                        ], content: v => v.Icon(["w-5 h-5"], name: b.Icon));
                        view.Text(["text-xs font-semibold text-[--text-primary]"], b.Name);
                    });
                }
            });
        });
    }

    private void RenderFeedbackPromptSection(UIView view, Guid uid)
    {
        var currentHackathon = _profiles.Value.GetValueOrDefault(uid)?.CurrentHackathonId
            ?? _hackathons.Value.Values.FirstOrDefault(h => h.IsActive)?.Id;

        if (currentHackathon is not { } hid) { return; }

        var alreadySubmitted = _feedbacks.Value.Any(f => f.UserId == uid && f.HackathonId == hid);
        if (alreadySubmitted)
        {
            view.Column([
                "bg-[--bg-success-primary] border border-[--border-success-subtle] rounded-2xl p-5 gap-2"
            ], content: view =>
            {
                view.Row(["items-center gap-2"], content: v =>
                {
                    v.Icon(["w-4 h-4 text-[--text-success-primary]"], name: "check-circle");
                    v.Text(["text-sm font-semibold text-[--text-success-secondary]"], "Thanks for your feedback!");
                });
            });
            return;
        }

        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-4 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center gap-2"], content: v =>
            {
                v.Icon(["w-4 h-4 text-[--text-brand-secondary]"], name: "message-square-text");
                v.Text(["text-base font-semibold text-[--text-primary]"], "How was the hackathon?");
            });

            view.Text(["text-xs text-[--text-tertiary]"], "Your feedback helps organisers improve future events.");

            view.Column(["gap-3 mt-2"], content: view =>
            {
                RenderStarRating(view, "Overall experience", _fbRating.Value, v => _fbRating.Value = v);
                RenderStarRating(view, "Likelihood to recommend (0-10)", _fbNps.Value, v => _fbNps.Value = v, 10);

                view.FieldArea("What worked well?", _fbWorked.Value,
                    "Small group size, AI matching was accurate, workshops were great...",
                    onValueChange: async v => { _fbWorked.Value = v; });

                view.FieldArea("What could be improved?", _fbImprove.Value,
                    "Venue acoustics, wifi reliability...",
                    onValueChange: async v => { _fbImprove.Value = v; });

                view.Button([Button.PrimaryMd, "w-fit mt-2"], "Submit feedback",
                    onClick: async () =>
                    {
                        await SaveFeedbackAsync(new HackathonFeedback
                        {
                            HackathonId = hid,
                            UserId = uid,
                            OverallRating = _fbRating.Value,
                            Nps = _fbNps.Value,
                            WhatWorked = _fbWorked.Value,
                            WhatCouldImprove = _fbImprove.Value
                        });
                        _fbWorked.Value = "";
                        _fbImprove.Value = "";
                        SetStatus("Thanks for the feedback!");
                    });
            });
        });
    }

    private static void RenderStarRating(UIView view, string label, int value, Action<int> onChange, int max = 5)
    {
        view.Column(["gap-1.5"], content: view =>
        {
            view.Text(["text-xs font-medium text-[--text-secondary]"], label);
            view.Row(["gap-1"], content: view =>
            {
                for (var i = 1; i <= max; i++)
                {
                    var v = i;
                    var active = i <= value;
                    var style = active
                        ? "w-7 h-7 rounded flex items-center justify-center cursor-pointer bg-amber-100 text-[--text-warning-primary]"
                        : "w-7 h-7 rounded flex items-center justify-center cursor-pointer bg-[--bg-muted] text-[--text-quaternary] hover:bg-[--bg-secondary-hover]";
                    view.Box([style], onClick: async () => onChange(v),
                        content: b => b.Icon(["w-4 h-4"], name: active ? "star" : "star"));
                }
            });
        });
    }

    private static void StatCard(UIView view, string icon, string label, int value, string iconColorClass, string iconBgClass)
    {
        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-5 gap-3 shadow-sm",
            "hover:shadow-md hover:border-[--border-primary] transition-all"
        ], content: view =>
        {
            view.Row(["items-center justify-between"], content: view =>
            {
                view.Box([
                    $"w-10 h-10 rounded-xl flex items-center justify-center {iconBgClass}"
                ], content: v => v.Icon([$"w-5 h-5 {iconColorClass}"], name: icon));

                view.Text(["text-xs font-medium text-[--text-tertiary] uppercase tracking-wider"], label);
            });

            view.Text(["text-3xl font-bold tracking-tight text-[--text-primary] tabular-nums"], value.ToString());
        });
    }
}
