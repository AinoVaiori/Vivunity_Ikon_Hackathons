public partial class VivunityApp
{
    private readonly ClientReactive<ProfileReview?> _profileReview = new(null);
    private readonly ClientReactive<bool> _isReviewing = new(false);

    private void RenderProfilePage(UIView view)
    {
        var viewingOtherId = _viewingUserId.Value;
        var isOtherUser = viewingOtherId.HasValue && viewingOtherId != _currentUserId.Value;

        if (isOtherUser && viewingOtherId is { } vid)
        {
            RenderPublicProfileView(view, vid);
            return;
        }

        view.Column([
            "flex-1 p-8 max-w-[820px] mx-auto gap-6 w-full"
        ], content: view =>
        {
            view.Column(["gap-1.5"], content: view =>
            {
                view.Text(["text-3xl font-bold tracking-tight text-[--text-primary] font-heading"], "Your profile");
                view.Text(["text-sm text-[--text-tertiary]"],
                    "Tell the AI about yourself in plain words. The more specific, the better your matches.");
            });

            if (CurrentProfile is not { } profile)
            {
                view.Text(["text-sm text-[--text-tertiary]"], "Loading\u2026");
                return;
            }

            RenderIdentitySection(view, profile);
            RenderProfileTextSection(view, profile);
            RenderLinksSection(view, profile);
            RenderAiReviewSection(view, profile);
        });
    }

    private void RenderPublicProfileView(UIView view, Guid userId)
    {
        view.Column([
            "flex-1 p-8 max-w-[760px] mx-auto gap-6 w-full"
        ], content: view =>
        {
            view.Row(["items-center gap-2"], content: v =>
            {
                v.Box([
                    "inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg cursor-pointer text-xs",
                    "text-[--text-tertiary] hover:text-[--text-secondary] hover:bg-[--bg-secondary]"
                ], onClick: async () =>
                {
                    _viewingUserId.Value = null;
                    NavigateTo(VivPage.Matches);
                }, content: b =>
                {
                    b.Icon(["w-3.5 h-3.5"], name: "arrow-left");
                    b.Text(text: "Back to matches");
                });
            });

            if (!_users.Value.TryGetValue(userId, out var user) || !_profiles.Value.TryGetValue(userId, out var profile))
            {
                view.Text(["text-sm text-[--text-tertiary]"], "User not found");
                return;
            }

            view.Column([
                "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-8 gap-5 shadow-sm"
            ], content: view =>
            {
                view.Row(["items-start gap-5"], content: view =>
                {
                    if (profile.Avatar != null && profile.AvatarMime != null)
                    {
                        view.Image([
                            "w-24 h-24 rounded-full object-cover",
                            "ring-4 ring-[--bg-card] shadow-md"
                        ], data: profile.Avatar, mimeType: profile.AvatarMime, alt: user.DisplayName);
                    }
                    else
                    {
                        view.Box([
                            "w-24 h-24 rounded-full flex items-center justify-center text-3xl font-bold text-white shrink-0",
                            "bg-gradient-to-br from-[--brand-400] to-[--brand-600]",
                            "ring-4 ring-[--bg-card] shadow-md"
                        ], content: v => v.Text(text: user.DisplayName.Length > 0 ? user.DisplayName[..1].ToUpper() : "?"));
                    }

                    view.Column(["flex-1 gap-2 pt-2"], content: view =>
                    {
                        view.Text(["text-2xl font-bold tracking-tight text-[--text-primary]"], user.DisplayName);

                        if (profile.LookingForTeam)
                        {
                            view.Box([
                                "inline-flex items-center gap-1 px-2 py-0.5 rounded-md w-fit",
                                "bg-[--bg-success-primary] text-[--text-success-primary] border border-[--border-success-subtle] text-[11px] font-medium"
                            ], content: v =>
                            {
                                v.Icon(["w-3 h-3"], name: "user-plus");
                                v.Text(text: "Looking for a team");
                            });
                        }

                        view.Text(["text-[11px] text-[--text-quaternary]"], $"Experience: {profile.Experience}");
                    });
                });

                if (!string.IsNullOrWhiteSpace(profile.ProfileText))
                {
                    view.Column(["gap-1 pt-3 border-t border-[--border-tertiary]"], content: v =>
                    {
                        v.Text(["text-[10px] uppercase tracking-wider font-semibold text-[--text-quaternary]"], "About");
                        v.Text(["text-sm text-[--text-secondary] leading-relaxed whitespace-pre-wrap"], profile.ProfileText);
                    });
                }

                if (profile.Skills.Count > 0)
                {
                    view.Column(["gap-1.5"], content: view =>
                    {
                        view.Text(["text-[10px] uppercase tracking-wider font-semibold text-[--text-quaternary]"], "Skills");
                        view.Row(["gap-1.5 flex-wrap"], content: v =>
                        {
                            foreach (var skill in profile.Skills)
                            {
                                v.Box([
                                    "px-2 py-0.5 rounded-md text-[11px] font-medium",
                                    "bg-[--bg-muted] text-[--text-secondary] border border-[--border-secondary]"
                                ], content: b => b.Text(text: skill));
                            }
                        });
                    });
                }

                var myBadgeIds = _userBadges.Value.Where(ub => ub.UserId == userId).Select(ub => ub.BadgeId).ToHashSet();
                var myBadges = _badges.Value.Where(b => myBadgeIds.Contains(b.Id)).ToList();
                if (myBadges.Count > 0)
                {
                    view.Column(["gap-1.5 pt-3 border-t border-[--border-tertiary]"], content: view =>
                    {
                        view.Text(["text-[10px] uppercase tracking-wider font-semibold text-[--text-quaternary]"], "Badges");
                        view.Row(["gap-2 flex-wrap"], content: view =>
                        {
                            foreach (var b in myBadges)
                            {
                                view.Box([
                                    "inline-flex items-center gap-1.5 px-2 py-1 rounded-lg",
                                    $"bg-{b.Color}-50 text-{b.Color}-700 border border-{b.Color}-200"
                                ], content: v =>
                                {
                                    v.Icon(["w-3 h-3"], name: b.Icon);
                                    v.Text(["text-[11px] font-medium"], b.Name);
                                });
                            }
                        });
                    });
                }

                view.Row(["gap-2 pt-4 border-t border-[--border-tertiary]"], content: view =>
                {
                    view.Box([
                        "inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg cursor-pointer",
                        "bg-[--bg-brand-solid] hover:bg-[--bg-brand-solid-hover] text-white text-xs font-semibold"
                    ], onClick: async () =>
                    {
                        _messagingPartnerId.Value = userId;
                        await LoadConversationAsync(userId);
                        NavigateTo(VivPage.Messages);
                    }, content: v =>
                    {
                        v.Icon(["w-3.5 h-3.5"], name: "message-circle");
                        v.Text(text: "Message");
                    });
                });
            });
        });
    }

    private void RenderIdentitySection(UIView view, Profile profile)
    {
        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-5 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-start gap-5"], content: view =>
            {
                view.Column(["items-center gap-2"], content: view =>
                {
                    if (profile.Avatar != null && profile.AvatarMime != null)
                    {
                        view.Image([
                            "w-24 h-24 rounded-full object-cover",
                            "ring-4 ring-white shadow-[0_8px_24px_-4px_rgba(0,0,0,0.12)]"
                        ], data: profile.Avatar, mimeType: profile.AvatarMime, alt: "Avatar");
                    }
                    else
                    {
                        view.Box([
                            "w-24 h-24 rounded-full flex items-center justify-center text-3xl font-bold text-white",
                            "bg-gradient-to-br from-[--brand-400] to-[--brand-600]",
                            "ring-4 ring-white shadow-[0_8px_24px_-4px_rgba(0,0,0,0.12)]"
                        ], content: v => v.Text(text: CurrentUser?.DisplayName.Length > 0
                            ? CurrentUser.DisplayName[..1].ToUpper() : "?"));
                    }

                    view.FileUpload(
                        style: [
                            "text-[11px] font-medium text-[--text-brand-secondary] hover:text-[--text-brand-primary]",
                            "cursor-pointer transition-colors"
                        ],
                        accept: ["image/*"],
                        maxFileSize: 5 * 1024 * 1024,
                        onUploadComplete: async args =>
                        {
                            if (string.IsNullOrEmpty(args.LocalTempFilePath)) { return; }
                            profile.Avatar = await System.IO.File.ReadAllBytesAsync(args.LocalTempFilePath);
                            profile.AvatarMime = args.MimeType;
                            await SaveProfileAsync(profile);
                        },
                        content: v => v.Text(text: "Change photo"));
                });

                view.Column(["flex-1 gap-4 pt-1"], content: view =>
                {
                    view.Field("Display name", CurrentUser?.DisplayName ?? "",
                        placeholder: "Your name",
                        onValueChange: async v =>
                        {
                            if (CurrentUser is { } u) { await SaveUserDisplayNameAsync(u.Id, v); }
                        });

                    view.Box([
                        "inline-flex items-center gap-3 px-4 py-2.5 rounded-xl cursor-pointer w-fit",
                        profile.LookingForTeam
                            ? "bg-[--bg-success-primary] border border-[--border-success-subtle] text-[--text-success-primary]"
                            : "bg-[--bg-secondary] border border-[--border-secondary] text-[--text-tertiary]",
                        "transition-colors"
                    ], onClick: async () =>
                    {
                        profile.LookingForTeam = !profile.LookingForTeam;
                        await SaveProfileAsync(profile);
                    }, content: v =>
                    {
                        v.Box([
                            "w-4 h-4 rounded-full flex items-center justify-center",
                            profile.LookingForTeam ? "bg-emerald-500" : "bg-[--bg-quaternary]"
                        ], content: b =>
                        {
                            if (profile.LookingForTeam)
                            {
                                b.Icon(["w-2.5 h-2.5 text-white"], name: "check");
                            }
                        });
                        v.Text(["text-sm font-medium"], "Looking for a team");
                    });
                });
            });
        });
    }

    private void RenderProfileTextSection(UIView view, Profile profile)
    {
        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-3 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center justify-between"], content: view =>
            {
                view.Column(["gap-0.5"], content: v =>
                {
                    v.Text(["text-base font-semibold text-[--text-primary]"], "About you");
                    v.Text(["text-xs text-[--text-tertiary]"], "The AI reads this to find your best teammates");
                });
                view.Text([
                    "text-[11px] font-mono tabular-nums text-[--text-quaternary]"
                ], $"{profile.ProfileText.Length} chars");
            });

            view.Box([
                "relative rounded-xl",
                "focus-within:shadow-[0_0_0_3px_var(--brand-100)] transition-all"
            ], content: view =>
            {
                view.TextArea([
                    "w-full px-4 py-3 border border-[--border-secondary] rounded-xl text-sm min-h-[240px] bg-[--bg-card]",
                    "focus:border-[--border-brand] outline-none leading-relaxed"
                ], value: profile.ProfileText,
                    placeholder: "I'm a backend engineer who spent 5 years at a fintech startup. I love Go and Rust, but I'm really interested in learning how to build AI features. I work best in focused sprints with clear deadlines. For this hackathon I'm hoping to team up with a designer and maybe a frontend person \u2014 I can own the backend and any AI/LLM integration.",
                    onValueChange: async v =>
                    {
                        profile.ProfileText = v;
                        await SaveProfileAsync(profile);
                    });
            });
        });
    }

    private void RenderLinksSection(UIView view, Profile profile)
    {
        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-4 shadow-sm"
        ], content: view =>
        {
            view.Text(["text-base font-semibold text-[--text-primary]"], "Links");

            view.Box(["grid grid-cols-1 md:grid-cols-2 gap-4"], content: view =>
            {
                view.Field("GitHub", profile.GithubUrl, "github.com/yourname",
                    onValueChange: async v => { profile.GithubUrl = v; await SaveProfileAsync(profile); });
                view.Field("LinkedIn", profile.LinkedinUrl, "linkedin.com/in/yourname",
                    onValueChange: async v => { profile.LinkedinUrl = v; await SaveProfileAsync(profile); });
            });

            view.Field("Contact email", profile.ContactEmail, "you@example.com",
                onValueChange: async v => { profile.ContactEmail = v; await SaveProfileAsync(profile); });
        });
    }

    private void RenderAiReviewSection(UIView view, Profile profile)
    {
        view.Column([
            "relative overflow-hidden rounded-2xl p-6 gap-4",
            "bg-gradient-to-br from-[--bg-brand-primary] via-[--bg-card] to-[--bg-card]",
            "border border-[--border-brand-secondary]",
            "shadow-[0_1px_3px_rgba(0,0,0,0.04)]"
        ], content: view =>
        {
            view.Box([
                "absolute -top-20 -right-20 w-40 h-40 rounded-full",
                "bg-gradient-to-br from-[--bg-brand-secondary] to-[--bg-brand-hover] opacity-30 blur-3xl"
            ]);

            view.Row(["items-start gap-4 relative z-10"], content: view =>
            {
                view.Box([
                    "w-11 h-11 rounded-xl flex items-center justify-center shrink-0",
                    "bg-gradient-to-br from-[--brand-500] to-[--brand-700]",
                    "shadow-[0_4px_12px_-2px_rgba(126,86,216,0.4)]"
                ], content: v => v.Icon(["w-5 h-5 text-white"], name: "sparkles"));

                view.Column(["flex-1 gap-2"], content: view =>
                {
                    view.Text(["text-base font-semibold text-[--text-primary]"], "AI profile review");
                    view.Text(["text-xs text-[--text-tertiary] leading-relaxed"],
                        "Get specific, actionable feedback on your profile text \u2014 what to add, what to clarify, what to emphasize.");

                    view.Box([
                        "group inline-flex items-center gap-2 px-4 py-2 rounded-lg cursor-pointer mt-2 w-fit",
                        _isReviewing.Value || string.IsNullOrWhiteSpace(profile.ProfileText)
                            ? "bg-[--bg-muted] text-[--text-quaternary] cursor-not-allowed"
                            : "bg-[--bg-brand-solid] hover:bg-[--bg-brand-solid-hover] text-white shadow-sm transition-all"
                    ], onClick: _isReviewing.Value || string.IsNullOrWhiteSpace(profile.ProfileText)
                        ? null
                        : async () =>
                    {
                        _isReviewing.Value = true;
                        try { _profileReview.Value = await ReviewProfileAsync(profile); }
                        catch (Exception ex) { SetStatus($"Review failed: {ex.Message}"); }
                        finally { _isReviewing.Value = false; }
                    }, content: v =>
                    {
                        if (_isReviewing.Value)
                        {
                            v.Box(["w-3.5 h-3.5 rounded-full border-2 border-white/50 border-t-white animate-spin"]);
                            v.Text(["text-sm font-semibold"], "Analyzing\u2026");
                        }
                        else
                        {
                            v.Icon(["w-3.5 h-3.5"], name: "wand-2");
                            v.Text(["text-sm font-semibold"], "Review my profile");
                        }
                    });
                });
            });

            if (_profileReview.Value is { } review)
            {
                view.Column([
                    "relative z-10 bg-[--bg-card] rounded-xl p-5 gap-4",
                    "border border-[--border-brand-secondary] shadow-sm mt-2"
                ], content: view =>
                {
                    view.Row(["items-center gap-3"], content: view =>
                    {
                        view.Box(["flex-1 h-2 rounded-full bg-[--bg-muted] overflow-hidden"], content: v =>
                        {
                            var pct = Math.Max(0, Math.Min(100, review.CompletenessScore * 10));
                            v.Box([
                                "h-full rounded-full transition-all duration-500",
                                "bg-gradient-to-r from-[--brand-400] to-[--brand-600]",
                                $"w-[{pct}%]"
                            ]);
                        });
                        view.Text([
                            "text-sm font-bold text-[--text-brand-primary] tabular-nums"
                        ], $"{review.CompletenessScore}/10");
                    });

                    view.Text(["text-sm text-[--text-secondary] leading-relaxed"], review.Feedback);

                    if (review.Suggestions.Count > 0)
                    {
                        view.Column(["gap-2 pt-3 border-t border-[--border-tertiary]"], content: view =>
                        {
                            view.Text([
                                "text-[10px] font-semibold uppercase tracking-wider text-[--text-tertiary]"
                            ], "Suggestions");
                            foreach (var s in review.Suggestions)
                            {
                                view.Row(["items-start gap-2"], content: v =>
                                {
                                    v.Box([
                                        "w-1 h-1 rounded-full bg-[--bg-brand-solid] mt-2 shrink-0"
                                    ]);
                                    v.Text(["text-sm text-[--text-secondary] flex-1 leading-relaxed"], s);
                                });
                            }
                        });
                    }
                });
            }
        });
    }
}
