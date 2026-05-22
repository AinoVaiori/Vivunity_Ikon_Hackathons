public partial class VivunityApp
{
    private void RenderOrgParticipantsPanel(UIView view, Hackathon hack)
    {
        var applications = _participantApps.Value.Where(a => a.HackathonId == hack.Id).ToList();
        var checkedInSet = _checkins.Value.Where(c => c.HackathonId == hack.Id).Select(c => c.UserId).ToHashSet();

        view.Column(["gap-4"], content: view =>
        {
            RenderPendingApplicationsSection(view, hack, applications);
            RenderApprovedParticipantsSection(view, hack, applications, checkedInSet);
        });
    }

    private void RenderPendingApplicationsSection(UIView view, Hackathon hack, List<ParticipantApplication> applications)
    {
        var pending = applications.Where(a => a.Status == ApplicationStatus.Pending).ToList();

        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-5 gap-3 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center justify-between"], content: v =>
            {
                v.Text(["text-sm font-semibold text-[--text-primary]"], "Pending applications");
                v.Box(["px-2 py-0.5 rounded-full bg-[--bg-warning-secondary] text-[--text-warning-primary] text-[10px] font-semibold"],
                    content: b => b.Text(text: pending.Count.ToString()));
            });

            if (pending.Count == 0)
            {
                view.Text(["text-xs text-[--text-tertiary] italic py-2"], "No pending applications");
                return;
            }

            foreach (var app_ in pending)
            {
                if (!_users.Value.TryGetValue(app_.UserId, out var user)) { continue; }
                var profile = _profiles.Value.GetValueOrDefault(app_.UserId);

                view.Row([
                    "items-start gap-3 py-3 border-b border-[--border-tertiary] last:border-0"
                ], content: view =>
                {
                    view.Box([
                        "w-9 h-9 rounded-full flex items-center justify-center text-xs font-bold text-white shrink-0",
                        "bg-gradient-to-br from-[--brand-400] to-[--brand-600]"
                    ], content: v => v.Text(text: user.DisplayName.Length > 0 ? user.DisplayName[..1].ToUpper() : "?"));

                    view.Column(["gap-0.5 flex-1 min-w-0"], content: v =>
                    {
                        v.Text(["text-sm font-semibold text-[--text-primary] truncate"], user.DisplayName);
                        v.Text(["text-[11px] text-[--text-tertiary]"], $"Applied {app_.CreatedAt:MMM dd, HH:mm}");
                        if (profile != null && !string.IsNullOrWhiteSpace(profile.ProfileText))
                        {
                            var preview = profile.ProfileText.Length > 120
                                ? profile.ProfileText[..120] + "\u2026"
                                : profile.ProfileText;
                            v.Text(["text-xs text-[--text-tertiary] italic mt-1 leading-relaxed"], preview);
                        }
                    });

                    view.Row(["gap-1.5 shrink-0"], content: view =>
                    {
                        view.Box([
                            "px-3 py-1.5 rounded-lg cursor-pointer text-xs font-semibold",
                            "bg-[--bg-success-solid] hover:bg-[--bg-success-solid-hover] text-white"
                        ], onClick: async () =>
                        {
                            app_.Status = ApplicationStatus.Approved;
                            await SaveParticipantAppAsync(app_);
                        }, content: v => v.Text(text: "Approve"));

                        view.Box([
                            "px-3 py-1.5 rounded-lg cursor-pointer text-xs font-semibold",
                            "bg-[--bg-muted] hover:bg-[--bg-tertiary-hover] text-[--text-secondary]"
                        ], onClick: async () =>
                        {
                            app_.Status = ApplicationStatus.Rejected;
                            await SaveParticipantAppAsync(app_);
                        }, content: v => v.Text(text: "Reject"));
                    });
                });
            }
        });
    }

    private void RenderApprovedParticipantsSection(UIView view, Hackathon hack, List<ParticipantApplication> applications, HashSet<Guid> checkedInSet)
    {
        var approved = applications.Where(a => a.Status == ApplicationStatus.Approved).ToList();

        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-5 gap-3 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center justify-between"], content: v =>
            {
                v.Text(["text-sm font-semibold text-[--text-primary]"], "Approved participants & check-in");
                v.Text(["text-[11px] text-[--text-tertiary] tabular-nums"],
                    $"{checkedInSet.Count}/{approved.Count} checked in");
            });

            if (approved.Count == 0)
            {
                view.Text(["text-xs text-[--text-tertiary] italic py-2"], "No approved participants yet");
                return;
            }

            foreach (var app_ in approved)
            {
                if (!_users.Value.TryGetValue(app_.UserId, out var user)) { continue; }
                var checkedIn = checkedInSet.Contains(app_.UserId);

                view.Row([
                    "items-center gap-3 py-2 border-b border-[--border-tertiary] last:border-0"
                ], content: view =>
                {
                    view.Box([
                        "w-7 h-7 rounded-full flex items-center justify-center text-[10px] font-bold text-white shrink-0",
                        "bg-gradient-to-br from-[--brand-400] to-[--brand-600]"
                    ], content: v => v.Text(text: user.DisplayName.Length > 0 ? user.DisplayName[..1].ToUpper() : "?"));

                    view.Text(["text-sm text-[--text-primary] flex-1 truncate"], user.DisplayName);

                    view.Box([
                        "inline-flex items-center gap-1.5 px-3 py-1 rounded-lg cursor-pointer text-xs font-medium",
                        checkedIn
                            ? "bg-[--bg-success-secondary] text-[--text-success-primary] border border-[--border-success-subtle]"
                            : "bg-[--bg-muted] text-[--text-tertiary] border border-[--border-secondary] hover:bg-[--bg-secondary-hover]"
                    ], onClick: checkedIn ? null : async () => { await CheckInAsync(hack.Id, app_.UserId); },
                        content: v =>
                    {
                        if (checkedIn)
                        {
                            v.Icon(["w-3 h-3"], name: "check");
                        }
                        v.Text(text: checkedIn ? "Checked in" : "Check in");
                    });
                });
            }
        });
    }

    private readonly ClientReactive<string> _newBadgeName = new("");
    private readonly ClientReactive<string> _newBadgeDesc = new("");
    private readonly ClientReactive<string> _newBadgeIcon = new("award");

    private void RenderOrgBadgesPanel(UIView view, Hackathon hack)
    {
        var hackBadges = _badges.Value.Where(b => b.HackathonId == hack.Id || b.HackathonId == null).ToList();

        view.Column(["gap-4"], content: view =>
        {
            view.Column([
                "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-5 gap-3 shadow-sm"
            ], content: view =>
            {
                view.Row(["items-center justify-between"], content: v =>
                {
                    v.Text(["text-sm font-semibold text-[--text-primary]"], $"Badges ({hackBadges.Count})");
                });

                view.Box(["grid grid-cols-1 md:grid-cols-2 gap-3"], content: view =>
                {
                    foreach (var b in hackBadges)
                    {
                        RenderBadgeCard(view, hack, b);
                    }
                });
            });

            view.Column([
                "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-5 gap-3 shadow-sm"
            ], content: view =>
            {
                view.Text(["text-sm font-semibold text-[--text-primary]"], "Create new badge");
                view.Field("Name", _newBadgeName.Value, "e.g. Best Design",
                    onValueChange: async v => { _newBadgeName.Value = v; });
                view.FieldArea("Description", _newBadgeDesc.Value, "What does this badge recognize?",
                    onValueChange: async v => { _newBadgeDesc.Value = v; });
                view.Field("Icon (lucide name)", _newBadgeIcon.Value, "award",
                    onValueChange: async v => { _newBadgeIcon.Value = v; });
                view.Button([Button.PrimaryMd, "w-fit mt-2"], "Create badge",
                    disabled: string.IsNullOrWhiteSpace(_newBadgeName.Value),
                    onClick: async () =>
                    {
                        await SaveBadgeAsync(new Badge
                        {
                            HackathonId = hack.Id,
                            Name = _newBadgeName.Value,
                            Description = _newBadgeDesc.Value,
                            Icon = _newBadgeIcon.Value,
                            Color = "indigo"
                        });
                        _newBadgeName.Value = "";
                        _newBadgeDesc.Value = "";
                        _newBadgeIcon.Value = "award";
                        SetStatus("Badge created");
                    });
            });
        });
    }

    private void RenderBadgeCard(UIView view, Hackathon hack, Badge b)
    {
        var awardedUserIds = _userBadges.Value.Where(ub => ub.BadgeId == b.Id).Select(ub => ub.UserId).ToHashSet();
        var participantIds = _participantApps.Value
            .Where(a => a.HackathonId == hack.Id && a.Status == ApplicationStatus.Approved)
            .Select(a => a.UserId)
            .ToList();

        view.Column([
            "border border-[--border-secondary] rounded-xl p-4 gap-2 bg-[--bg-secondary]"
        ], content: view =>
        {
            view.Row(["items-center gap-2"], content: v =>
            {
                v.Box([
                    "w-8 h-8 rounded-full flex items-center justify-center",
                    $"bg-{b.Color}-100 text-{b.Color}-600"
                ], content: b2 => b2.Icon(["w-4 h-4"], name: b.Icon));
                v.Column(["gap-0 flex-1 min-w-0"], content: c =>
                {
                    c.Text(["text-sm font-semibold text-[--text-primary] truncate"], b.Name);
                    c.Text(["text-[10px] text-[--text-tertiary]"], $"{awardedUserIds.Count} awarded");
                });
            });

            if (!string.IsNullOrEmpty(b.Description))
            {
                view.Text(["text-xs text-[--text-tertiary]"], b.Description);
            }

            view.Column(["gap-1 pt-2 border-t border-[--border-tertiary] mt-1"], content: view =>
            {
                view.Text(["text-[10px] font-semibold uppercase tracking-wider text-[--text-quaternary]"], "Award to");
                foreach (var uid in participantIds.Take(6))
                {
                    if (!_users.Value.TryGetValue(uid, out var u)) { continue; }
                    var already = awardedUserIds.Contains(uid);
                    view.Row(["items-center justify-between py-1"], content: view =>
                    {
                        view.Text(["text-xs text-[--text-secondary] truncate"], u.DisplayName);
                        view.Box([
                            "text-[10px] px-2 py-0.5 rounded cursor-pointer",
                            already
                                ? "bg-[--bg-success-secondary] text-[--text-success-primary] cursor-default"
                                : "text-[--text-brand-secondary] hover:bg-[--bg-brand-primary]"
                        ], onClick: already ? null : async () => { await AwardBadgeAsync(uid, b.Id); },
                            content: v => v.Text(text: already ? "\u2713 awarded" : "award"));
                    });
                }
                if (participantIds.Count > 6)
                {
                    view.Text(["text-[10px] text-[--text-quaternary] italic"], $"+ {participantIds.Count - 6} more participants");
                }
            });
        });
    }

    private void RenderOrgFeedbackPanel(UIView view, Hackathon hack)
    {
        var responses = _feedbacks.Value.Where(f => f.HackathonId == hack.Id).ToList();

        view.Column(["gap-4"], content: view =>
        {
            view.Box(["grid grid-cols-1 md:grid-cols-3 gap-3"], content: view =>
            {
                FeedbackStatCard(view, "Responses", responses.Count.ToString(), "message-square-text");
                FeedbackStatCard(view, "Avg rating",
                    responses.Count > 0 ? $"{responses.Average(r => r.OverallRating):F1}/5" : "\u2014",
                    "star");
                FeedbackStatCard(view, "Avg NPS",
                    responses.Count > 0 ? $"{responses.Average(r => r.Nps):F1}/10" : "\u2014",
                    "trending-up");
            });

            view.Column([
                "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-5 gap-3 shadow-sm"
            ], content: view =>
            {
                view.Text(["text-sm font-semibold text-[--text-primary]"], "Individual responses");

                if (responses.Count == 0)
                {
                    view.Text(["text-xs text-[--text-tertiary] italic py-2"], "No feedback yet");
                    return;
                }

                foreach (var r in responses.OrderByDescending(x => x.CreatedAt))
                {
                    var userName = _users.Value.TryGetValue(r.UserId, out var u) ? u.DisplayName : "Anonymous";

                    view.Column([
                        "py-3 border-b border-[--border-tertiary] last:border-0 gap-2"
                    ], content: view =>
                    {
                        view.Row(["items-center justify-between"], content: v =>
                        {
                            v.Text(["text-sm font-semibold text-[--text-primary]"], userName);
                            v.Row(["items-center gap-3 text-[11px] tabular-nums"], content: r2 =>
                            {
                                r2.Text(["text-[--text-warning-primary]"], $"\u2605 {r.OverallRating}/5");
                                r2.Text(["text-[--text-brand-secondary]"], $"NPS {r.Nps}/10");
                                r2.Text(["text-[--text-quaternary]"], r.CreatedAt.ToString("MMM dd"));
                            });
                        });

                        if (!string.IsNullOrEmpty(r.WhatWorked))
                        {
                            view.Column(["gap-0.5"], content: v =>
                            {
                                v.Text(["text-[10px] uppercase tracking-wider font-semibold text-[--text-success-primary]"], "What worked");
                                v.Text(["text-xs text-[--text-secondary] leading-relaxed"], r.WhatWorked);
                            });
                        }

                        if (!string.IsNullOrEmpty(r.WhatCouldImprove))
                        {
                            view.Column(["gap-0.5"], content: v =>
                            {
                                v.Text(["text-[10px] uppercase tracking-wider font-semibold text-[--text-warning-primary]"], "Could improve");
                                v.Text(["text-xs text-[--text-secondary] leading-relaxed"], r.WhatCouldImprove);
                            });
                        }
                    });
                }
            });
        });
    }

    private static void FeedbackStatCard(UIView view, string label, string value, string icon)
    {
        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-xl p-4 gap-2 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center gap-2"], content: v =>
            {
                v.Icon(["w-4 h-4 text-[--text-brand-secondary]"], name: icon);
                v.Text(["text-xs font-medium text-[--text-tertiary] uppercase tracking-wider"], label);
            });
            view.Text(["text-2xl font-bold text-[--text-primary] tabular-nums"], value);
        });
    }
}
