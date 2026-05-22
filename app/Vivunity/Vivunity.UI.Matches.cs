public partial class VivunityApp
{
    private void RenderMatchesPage(UIView view)
    {
        view.Column([
            "flex-1 p-8 max-w-[960px] mx-auto gap-8 w-full"
        ], content: view =>
        {
            RenderMatchesHeader(view);

            if (CurrentProfile is { } profile && string.IsNullOrWhiteSpace(profile.ProfileText))
            {
                RenderEmptyProfilePrompt(view);
                return;
            }

            if (_matches.Value.Count > 0)
            {
                RenderFilterBar(view);
            }

            var filtered = _matches.Value
                .Where(m => _matchFilter.Value == "all" || m.Saved)
                .OrderByDescending(m => m.Score)
                .ToList();

            if (filtered.Count == 0 && !_isBusy.Value)
            {
                RenderEmptyMatchesState(view);
                return;
            }

            view.Column(["gap-4"], content: view =>
            {
                foreach (var match in filtered)
                {
                    RenderMatchCard(view, match);
                }
            });
        });
    }

    private void RenderMatchesHeader(UIView view)
    {
        view.Row(["items-start justify-between gap-6"], content: view =>
        {
            view.Column(["gap-1.5"], content: view =>
            {
                view.Text(["text-3xl font-bold tracking-tight text-[--text-primary] font-heading"], "Your matches");
                view.Text(["text-sm text-[--text-tertiary]"],
                    "AI-analyzed compatibility based on your profile");
            });

            view.Box([
                "group inline-flex items-center gap-2 px-4 py-2 rounded-lg cursor-pointer shrink-0",
                _isBusy.Value || CurrentProfile == null || string.IsNullOrWhiteSpace(CurrentProfile?.ProfileText)
                    ? "bg-[--bg-muted] text-[--text-quaternary] cursor-not-allowed"
                    : "bg-[--bg-brand-solid] hover:bg-[--bg-brand-solid-hover] text-white shadow-[0_4px_12px_-4px_rgba(126,86,216,0.5)] transition-all"
            ], onClick: _isBusy.Value ? null : async () =>
            {
                if (_currentUserId.Value is { } uid)
                {
                    await ComputeAllMatchesAsync(uid);
                }
            }, content: v =>
            {
                if (_isBusy.Value)
                {
                    v.Box(["w-4 h-4 rounded-full border-2 border-[--border-primary] border-t-[--text-secondary] animate-spin"]);
                    v.Text(["text-sm font-semibold"], "Analyzing\u2026");
                }
                else
                {
                    v.Icon(["w-4 h-4"], name: "sparkles");
                    v.Text(["text-sm font-semibold"], _matches.Value.Count > 0 ? "Re-analyze" : "Find matches");
                }
            });
        });
    }

    private void RenderEmptyProfilePrompt(UIView view)
    {
        view.Column([
            "bg-gradient-to-br from-[--bg-brand-primary] to-[--bg-card]",
            "border border-[--border-brand-secondary] rounded-2xl p-8 gap-4 items-start",
            "shadow-sm"
        ], content: view =>
        {
            view.Box([
                "w-12 h-12 rounded-xl flex items-center justify-center",
                "bg-gradient-to-br from-[--bg-brand-secondary] to-[--bg-brand-hover]"
            ], content: v => v.Icon(["w-6 h-6 text-[--text-brand-primary]"], name: "file-text"));

            view.Column(["gap-2"], content: view =>
            {
                view.Text(["text-lg font-semibold text-[--text-primary]"], "Write your profile first");
                view.Text(["text-sm text-[--text-tertiary] leading-relaxed max-w-[480px]"],
                    "The AI needs a profile to analyze. A few sentences about your skills, interests, and work style is enough \u2014 the more specific, the better your matches.");
            });

            view.Box([
                "inline-flex items-center gap-2 px-4 py-2 rounded-lg cursor-pointer mt-2",
                "bg-[--bg-brand-solid] hover:bg-[--bg-brand-solid-hover] text-white text-sm font-semibold",
                "shadow-sm transition-all"
            ], onClick: async () => { NavigateTo(VivPage.Profile); }, content: v =>
            {
                v.Text(text: "Go to profile");
                v.Icon(["w-4 h-4"], name: "arrow-right");
            });
        });
    }

    private void RenderEmptyMatchesState(UIView view)
    {
        view.Column([
            "bg-[--bg-card] border border-dashed border-[--border-secondary] rounded-2xl py-16 items-center gap-3"
        ], content: view =>
        {
            view.Box([
                "w-14 h-14 rounded-full flex items-center justify-center",
                "bg-[--bg-secondary] border border-[--border-tertiary]"
            ], content: v => v.Icon(["w-6 h-6 text-[--text-quaternary]"], name: "users-round"));

            view.Text(["text-base font-semibold text-[--text-secondary]"],
                _matches.Value.Count == 0 ? "No matches yet" : "No saved matches");
            view.Text(["text-sm text-[--text-tertiary]"],
                _matches.Value.Count == 0
                    ? "Click \u201cFind matches\u201d to see your compatibility with other participants"
                    : "Star the matches you want to keep track of");
        });
    }

    private void RenderFilterBar(UIView view)
    {
        view.Row(["gap-2"], content: view =>
        {
            FilterChip(view, "all", "All", _matches.Value.Count);
            FilterChip(view, "saved", "Saved", _matches.Value.Count(m => m.Saved));
        });
    }

    private void FilterChip(UIView view, string filter, string label, int count)
    {
        var active = _matchFilter.Value == filter;
        var style = active
            ? "inline-flex items-center gap-1.5 px-3 py-1.5 rounded-full cursor-pointer " +
              "bg-[--bg-primary-solid] text-white text-xs font-semibold"
            : "inline-flex items-center gap-1.5 px-3 py-1.5 rounded-full cursor-pointer " +
              "bg-[--bg-card] border border-[--border-secondary] text-[--text-tertiary] text-xs font-medium " +
              "hover:border-[--border-primary] transition-colors";

        view.Box([style], onClick: async () => { _matchFilter.Value = filter; }, content: v =>
        {
            v.Text(text: label);
            v.Box([
                active
                    ? "px-1.5 rounded-full bg-white/20 text-[10px] tabular-nums"
                    : "px-1.5 rounded-full bg-[--bg-muted] text-[--text-tertiary] text-[10px] tabular-nums"
            ], content: b => b.Text(text: count.ToString()));
        });
    }

    private void RenderMatchCard(UIView view, UserMatch match)
    {
        if (!_users.Value.TryGetValue(match.MatchedUserId, out var user)) { return; }
        var profile = _profiles.Value.GetValueOrDefault(match.MatchedUserId);

        var scoreTint = match.Score >= 80 ? "emerald"
            : match.Score >= 60 ? "brand"
            : match.Score >= 40 ? "amber"
            : "rose";

        var scoreBarColor = match.Score >= 80 ? "bg-emerald-500"
            : match.Score >= 60 ? "bg-[--bg-brand-solid]"
            : match.Score >= 40 ? "bg-amber-500"
            : "bg-rose-500";

        view.Column([
            "group bg-[--bg-card] border border-[--border-secondary] rounded-2xl overflow-hidden",
            "shadow-[0_1px_3px_rgba(0,0,0,0.04)] hover:shadow-md hover:border-[--border-primary]",
            "transition-all duration-200"
        ], content: view =>
        {
            view.Box(["p-6 gap-4 flex flex-col"], content: view =>
            {
                view.Row(["items-start gap-4"], content: view =>
                {
                    if (profile?.Avatar != null)
                    {
                        view.Image([
                            "w-14 h-14 rounded-full object-cover shrink-0",
                            "ring-2 ring-white shadow-sm"
                        ], data: profile.Avatar, mimeType: profile.AvatarMime ?? "image/png", alt: user.DisplayName);
                    }
                    else
                    {
                        view.Box([
                            "w-14 h-14 rounded-full flex items-center justify-center shrink-0 text-lg font-bold text-white",
                            "bg-gradient-to-br from-[--brand-400] to-[--brand-600]",
                            "ring-2 ring-white shadow-sm"
                        ], content: v => v.Text(text: user.DisplayName.Length > 0 ? user.DisplayName[..1].ToUpper() : "?"));
                    }

                    view.Column(["flex-1 gap-1 min-w-0"], content: view =>
                    {
                        view.Row(["items-center gap-2"], content: v =>
                        {
                            v.Text(["text-base font-semibold text-[--text-primary] truncate"], user.DisplayName);
                            if (profile?.LookingForTeam == true)
                            {
                                v.Box([
                                    "px-1.5 py-0.5 rounded text-[10px] font-medium",
                                    "bg-[--bg-success-primary] text-[--text-success-primary] border border-[--border-success-subtle]"
                                ], content: b => b.Text(text: "open to team"));
                            }
                        });

                        if (profile != null && !string.IsNullOrWhiteSpace(profile.ProfileText))
                        {
                            var preview = profile.ProfileText.Length > 120
                                ? profile.ProfileText[..120] + "\u2026"
                                : profile.ProfileText;
                            view.Text(["text-xs text-[--text-tertiary] leading-relaxed"], preview);
                        }
                    });

                    view.Column(["items-end gap-1 shrink-0"], content: view =>
                    {
                        view.Text([$"text-2xl font-bold text-[--{scoreTint}-600] tabular-nums leading-none"], $"{match.Score:F0}");
                        view.Text(["text-[10px] uppercase tracking-wider text-[--text-quaternary] font-semibold"], "match");
                    });
                });

                view.Box(["h-1 rounded-full bg-[--bg-muted] overflow-hidden"], content: v =>
                {
                    v.Box([$"h-full {scoreBarColor} rounded-full", $"w-[{(int)Math.Clamp(match.Score, 0, 100)}%]"]);
                });

                view.Box([
                    "relative rounded-xl p-4",
                    "bg-gradient-to-br from-[--bg-brand-primary] to-[--bg-brand-secondary]",
                    "border border-[--border-brand-secondary]"
                ], content: view =>
                {
                    view.Row(["items-center gap-2 mb-2"], content: v =>
                    {
                        v.Icon(["w-3.5 h-3.5 text-[--text-brand-secondary]"], name: "sparkles");
                        v.Text(["text-[10px] font-semibold uppercase tracking-wider text-[--text-brand-primary]"], "AI rationale");
                    });
                    view.Text(["text-sm text-[--text-secondary] leading-relaxed"], match.Rationale);
                });

                if (match.RedFlags.Count > 0)
                {
                    view.Column(["gap-1.5"], content: view =>
                    {
                        view.Row(["items-center gap-1.5"], content: v =>
                        {
                            v.Icon(["w-3 h-3 text-[--text-warning-primary]"], name: "alert-triangle");
                            v.Text(["text-[10px] font-semibold uppercase tracking-wider text-[--text-warning-primary]"], "Things to consider");
                        });
                        foreach (var flag in match.RedFlags)
                        {
                            view.Text(["text-xs text-[--text-tertiary] pl-4"], $"\u2022 {flag}");
                        }
                    });
                }

                if (match.SuggestedRoles.Count > 0)
                {
                    view.Row(["gap-1.5 flex-wrap pt-1"], content: view =>
                    {
                        foreach (var role in match.SuggestedRoles)
                        {
                            view.Box([
                                "px-2 py-0.5 rounded-md text-[11px] font-medium",
                                "bg-[--bg-muted] text-[--text-secondary] border border-[--border-secondary]"
                            ], content: v => v.Text(text: role));
                        }
                    });
                }
            });

            view.Row([
                "px-6 py-3 border-t border-[--border-tertiary] bg-[--bg-background] gap-1 items-center"
            ], content: view =>
            {
                MatchActionButton(view, match.Saved ? "star" : "star",
                    match.Saved ? "Saved" : "Save",
                    match.Saved ? "text-[--text-warning-primary]" : "text-[--text-tertiary]",
                    async () =>
                    {
                        if (_currentUserId.Value is { } uid)
                        {
                            await ToggleSavedMatchAsync(uid, match.MatchedUserId, !match.Saved);
                        }
                    });

                MatchActionButton(view, "message-circle", "Message", "text-[--text-tertiary]", async () =>
                {
                    _messagingPartnerId.Value = match.MatchedUserId;
                    await LoadConversationAsync(match.MatchedUserId);
                    NavigateTo(VivPage.Messages);
                });

                MatchActionButton(view, "user-round", "View profile", "text-[--text-tertiary]", async () =>
                {
                    _viewingUserId.Value = match.MatchedUserId;
                    _page.Value = VivPage.Profile;
                });
            });
        });
    }

    private static void MatchActionButton(UIView view, string icon, string label, string colorClass, Func<Task> onClick)
    {
        view.Box([
            "inline-flex items-center gap-1.5 px-3 py-1.5 rounded-md cursor-pointer",
            $"{colorClass} hover:bg-[--bg-card] hover:shadow-sm text-xs font-medium",
            "transition-all"
        ], onClick: onClick, content: v =>
        {
            v.Icon(["w-3.5 h-3.5"], name: icon);
            v.Text(text: label);
        });
    }
}
