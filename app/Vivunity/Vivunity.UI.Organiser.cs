public partial class VivunityApp
{
    private readonly ClientReactive<string> _organiserTab = new("overview");

    private void RenderOrganiserPage(UIView view)
    {
        if (_activeHackathonId.Value is not { } hackId || !_hackathons.Value.TryGetValue(hackId, out var hack))
        {
            RenderOrganiserHomeScreen(view);
            return;
        }

        view.Row(["flex-1 min-h-screen bg-[--bg-secondary]"], content: view =>
        {
            RenderOrganiserChatPanel(view, hack);
            RenderOrganiserPreviewPanel(view, hack);
        });
    }

    private void RenderOrganiserHomeScreen(UIView view)
    {
        view.Column(["flex-1 p-8 max-w-[900px] mx-auto gap-6 w-full"], content: view =>
        {
            view.Column(["gap-1.5"], content: view =>
            {
                view.Text(["text-3xl font-bold tracking-tight text-[--text-primary] font-heading"], "Organiser");
                view.Text(["text-sm text-[--text-tertiary]"], "Select a hackathon to manage or create a new one.");
            });

            if (_currentUserId.Value is { } uid)
            {
                var mine = _hackathons.Value.Values
                    .Where(h => _organisers.Value.Any(o => o.UserId == uid && o.HackathonId == h.Id))
                    .ToList();

                if (mine.Count > 0)
                {
                    view.Box(["grid grid-cols-1 md:grid-cols-2 gap-3 mt-2"], content: view =>
                    {
                        foreach (var h in mine)
                        {
                            RenderOrganiserHomeCard(view, h);
                        }
                    });
                }
            }

            view.Box([
                "group inline-flex items-center gap-2 px-5 py-3 rounded-xl cursor-pointer mt-2 w-fit",
                "bg-[--bg-brand-solid] hover:bg-[--bg-brand-solid-hover] text-white font-semibold",
                "shadow-[0_8px_24px_-6px_rgba(126,86,216,0.5)]",
                "transition-all duration-200"
            ], onClick: async () => { await CreateHackathonAsync(); }, content: v =>
            {
                v.Icon(["w-4 h-4"], name: "plus");
                v.Text(text: "Create new hackathon");
            });
        });
    }

    private void RenderOrganiserHomeCard(UIView view, Hackathon hack)
    {
        view.Box([
            "group bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-5 gap-3 cursor-pointer",
            "shadow-sm hover:shadow-md hover:border-[--border-brand-secondary]",
            "transition-all duration-200"
        ], onClick: async () =>
        {
            _activeHackathonId.Value = hack.Id;
            await LoadOrganiserChatAsync(hack.Id);
        }, content: view =>
        {
            view.Row(["items-start justify-between gap-3"], content: view =>
            {
                view.Column(["gap-1 flex-1 min-w-0"], content: v =>
                {
                    v.Text(["text-base font-semibold text-[--text-primary] truncate"], hack.Name);
                    v.Text(["text-xs text-[--text-tertiary]"],
                        $"{hack.StartDate:MMM dd} \u2014 {hack.EndDate:MMM dd, yyyy}");
                });
                view.Box([
                    "px-2 py-0.5 rounded text-[10px] font-semibold uppercase tracking-wider shrink-0",
                    hack.Status == "Draft" ? "bg-[--bg-warning-primary] text-[--text-warning-primary] border border-[--border-warning-subtle]" :
                    hack.Status == "Active" ? "bg-[--bg-success-primary] text-[--text-success-primary] border border-[--border-success-subtle]" :
                    "bg-[--bg-muted] text-[--text-tertiary] border border-[--border-secondary]"
                ], content: v => v.Text(text: hack.Status));
            });
        });
    }

    private void RenderOrganiserChatPanel(UIView view, Hackathon hack)
    {
        view.Column([
            "w-[440px] min-h-screen bg-[--bg-card] border-r border-[--border-secondary] shrink-0"
        ], content: view =>
        {
            view.Column(["px-5 py-4 border-b border-[--border-tertiary] gap-1"], content: view =>
            {
                view.Row(["items-center justify-between"], content: view =>
                {
                    view.Column(["gap-0"], content: v =>
                    {
                        v.Text(["text-base font-semibold text-[--text-primary] truncate"], hack.Name);
                        v.Text(["text-[11px] text-[--text-tertiary]"],
                            $"{hack.StartDate:MMM dd} \u2014 {hack.EndDate:MMM dd}");
                    });
                    view.Box([
                        "text-xs text-[--text-quaternary] hover:text-[--text-secondary] cursor-pointer transition-colors"
                    ], onClick: async () => { _activeHackathonId.Value = null; },
                        content: v => v.Text(text: "\u2190 All"));
                });
            });

            view.Column(["flex-1 overflow-auto px-5 py-6 gap-4"], content: view =>
            {
                if (_organiserChats.Value.Count == 0)
                {
                    RenderOrganiserChatEmpty(view, hack);
                }

                foreach (var msg in _organiserChats.Value)
                {
                    RenderChatMessage(view, msg.Role == "user", msg.Content);
                }

                if (_isBusy.Value)
                {
                    view.Row(["items-center gap-2 px-3 py-2"], content: view =>
                    {
                        view.Box([
                            "w-1.5 h-1.5 rounded-full bg-[--bg-brand-solid] animate-pulse"
                        ]);
                        view.Box([
                            "w-1.5 h-1.5 rounded-full bg-[--bg-brand-solid] animate-pulse",
                            "[animation-delay:150ms]"
                        ]);
                        view.Box([
                            "w-1.5 h-1.5 rounded-full bg-[--bg-brand-solid] animate-pulse",
                            "[animation-delay:300ms]"
                        ]);
                        view.Text(["text-xs text-[--text-tertiary] ml-1"], "Thinking");
                    });
                }
            });

            view.Column(["px-5 py-4 border-t border-[--border-tertiary] bg-[--bg-card] gap-2"], content: view =>
            {
                view.Row([
                    "items-center gap-2 px-3 py-2.5 rounded-xl",
                    "border border-[--border-secondary] bg-[--bg-background]",
                    "focus-within:border-[--border-brand] focus-within:bg-[--bg-card] focus-within:shadow-[0_0_0_3px_var(--brand-100)]",
                    "transition-all duration-150"
                ], content: view =>
                {
                    view.Icon(["w-4 h-4 text-[--text-quaternary]"], name: "sparkles");
                    view.TextField(
                        ["flex-1 text-sm bg-transparent outline-none border-none"],
                        value: _organiserInput.Value,
                        placeholder: "Describe what you want\u2026",
                        disabled: _isBusy.Value,
                        onValueChange: async v => { _organiserInput.Value = v; },
                        onSubmit: async submitted =>
                        {
                            // Read the submitted value directly: clearOnSubmit
                            // fires a trailing onValueChange("") that races with
                            // onSubmit, so _organiserInput.Value can already be
                            // empty here.
                            var text = (submitted ?? "").Trim();
                            if (string.IsNullOrEmpty(text)) { return; }
                            _organiserInput.Value = "";
                            await SendOrganiserMessageAsync(hack.Id, text);
                        });
                });
            });
        });
    }

    private void RenderOrganiserChatEmpty(UIView view, Hackathon hack)
    {
        view.Column(["items-center gap-5 py-8"], content: view =>
        {
            view.Box([
                "w-14 h-14 rounded-2xl flex items-center justify-center",
                "bg-gradient-to-br from-[--bg-brand-secondary] to-[--bg-brand-hover]",
                "shadow-[0_8px_24px_-6px_rgba(126,86,216,0.3)]"
            ], content: v => v.Icon(["w-7 h-7 text-[--text-brand-primary]"], name: "sparkles"));

            view.Column(["items-center gap-1.5 text-center"], content: view =>
            {
                view.Text(["text-base font-semibold text-[--text-primary]"], "I'm your co-pilot");
                view.Text(["text-xs text-[--text-tertiary] max-w-[260px] leading-relaxed"],
                    "Describe the hackathon you want. I handle schedule, tracks, prizes, FAQ \u2014 everything.");
            });

            view.Column(["gap-2 w-full mt-2"], content: view =>
            {
                SuggestionChip(view, "\u26a1", "Set up a 36-hour AI hackathon next weekend in Helsinki");
                SuggestionChip(view, "\ud83c\udfa4", "Create 5 judging criteria for a sustainability track");
                SuggestionChip(view, "\ud83d\udcc5", "Draft a schedule with workshops and meals");
            });
        });
    }

    private void SuggestionChip(UIView view, string emoji, string text)
    {
        view.Box([
            "group flex items-start gap-2.5 px-3.5 py-2.5 rounded-xl cursor-pointer",
            "bg-[--bg-background] border border-[--border-tertiary]",
            "hover:bg-[--bg-card] hover:border-[--border-brand-secondary] hover:shadow-sm",
            "transition-all duration-150"
        ], onClick: async () =>
        {
            if (_activeHackathonId.Value is { } hackId)
            {
                await SendOrganiserMessageAsync(hackId, text);
            }
        }, content: v =>
        {
            v.Text(["text-sm shrink-0"], emoji);
            v.Text(["text-xs text-[--text-secondary] leading-relaxed flex-1 group-hover:text-[--text-primary]"], text);
        });
    }

    private void RenderChatMessage(UIView view, bool isUser, string content)
    {
        if (isUser)
        {
            view.Row(["justify-end"], content: view =>
            {
                view.Box([
                    "bg-[--bg-brand-solid] text-white rounded-2xl rounded-br-sm px-4 py-2.5 max-w-[85%]",
                    "shadow-[0_2px_8px_-2px_rgba(126,86,216,0.4)]"
                ], content: v =>
                    v.Text(["text-sm whitespace-pre-wrap leading-relaxed"], content));
            });
        }
        else
        {
            view.Row(["gap-2.5 items-start"], content: view =>
            {
                view.Box([
                    "w-7 h-7 rounded-lg flex items-center justify-center shrink-0 mt-0.5",
                    "bg-gradient-to-br from-[--bg-brand-secondary] to-[--bg-brand-hover]"
                ], content: v => v.Icon(["w-3.5 h-3.5 text-[--text-brand-primary]"], name: "sparkles"));

                view.Box([
                    "flex-1 bg-[--bg-card] border border-[--border-tertiary] rounded-2xl rounded-tl-sm px-4 py-2.5",
                    "shadow-[0_1px_2px_rgba(0,0,0,0.04)]"
                ], content: v =>
                    v.Text(["text-sm whitespace-pre-wrap leading-relaxed text-[--text-secondary]"], content));
            });
        }
    }

    private void RenderOrganiserPreviewPanel(UIView view, Hackathon hack)
    {
        view.Column(["flex-1 overflow-auto"], content: view =>
        {
            view.Column(["max-w-[800px] mx-auto px-8 py-8 gap-6 w-full"], content: view =>
            {
                view.Row(["items-center justify-between"], content: view =>
                {
                    view.Row(["items-center gap-2"], content: v =>
                    {
                        v.Box(["w-1.5 h-1.5 rounded-full bg-emerald-500 animate-pulse"]);
                        v.Text(["text-[10px] uppercase tracking-[0.1em] text-[--text-tertiary] font-semibold"], "Live preview");
                    });

                    view.Row(["gap-1.5 flex-wrap"], content: view =>
                    {
                        PreviewTabChip(view, "overview", "Overview");
                        PreviewTabChip(view, "teams", "Teams");
                        PreviewTabChip(view, "participants", "Participants");
                        PreviewTabChip(view, "submissions", "Submissions");
                        PreviewTabChip(view, "judging", "Judging");
                        PreviewTabChip(view, "leaderboard", "Leaderboard");
                        PreviewTabChip(view, "badges", "Badges");
                        PreviewTabChip(view, "feedback", "Feedback");
                    });
                });

                switch (_organiserTab.Value)
                {
                    case "overview": RenderOrgOverviewPreview(view, hack); break;
                    case "teams": RenderOrgTeamsPanel(view, hack); break;
                    case "participants": RenderOrgParticipantsPanel(view, hack); break;
                    case "submissions": RenderOrgSubmissionsPanel(view, hack); break;
                    case "judging": RenderOrgJudgingPanel(view, hack); break;
                    case "leaderboard": RenderOrgLeaderboardPanel(view, hack); break;
                    case "badges": RenderOrgBadgesPanel(view, hack); break;
                    case "feedback": RenderOrgFeedbackPanel(view, hack); break;
                    default: RenderOrgOverviewPreview(view, hack); break;
                }
            });
        });
    }

    private void PreviewTabChip(UIView view, string tab, string label)
    {
        var active = _organiserTab.Value == tab;
        var style = active
            ? "px-3 py-1.5 rounded-lg cursor-pointer text-xs font-semibold " +
              "bg-[--bg-card] shadow-sm text-[--text-primary] border border-[--border-secondary]"
            : "px-3 py-1.5 rounded-lg cursor-pointer text-xs font-medium " +
              "text-[--text-tertiary] hover:text-[--text-secondary] hover:bg-white/50 " +
              "transition-colors";
        view.Box([style], onClick: async () => { _organiserTab.Value = tab; },
            content: v => v.Text(text: label));
    }

    private void RenderOrgOverviewPreview(UIView view, Hackathon hack)
    {
        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl overflow-hidden shadow-sm"
        ], content: view =>
        {
            view.Box([
                "h-2 w-full",
                "bg-gradient-to-r from-[--brand-500] via-[--brand-400] to-[--brand-600]"
            ]);

            view.Column(["p-6 gap-4"], content: view =>
            {
                view.Column(["gap-2"], content: view =>
                {
                    view.Text(["text-3xl font-bold tracking-tight text-[--text-primary] font-heading leading-tight"],
                        string.IsNullOrEmpty(hack.Name) ? "Untitled hackathon" : hack.Name);

                    if (!string.IsNullOrEmpty(hack.TagLine))
                    {
                        view.Text(["text-base text-[--text-tertiary]"], hack.TagLine);
                    }

                    view.Row(["items-center gap-4 pt-2 text-xs text-[--text-tertiary]"], content: view =>
                    {
                        view.Row(["items-center gap-1.5"], content: v =>
                        {
                            v.Icon(["w-3.5 h-3.5"], name: "calendar");
                            v.Text(text: $"{hack.StartDate:MMM dd} \u2014 {hack.EndDate:MMM dd, yyyy}");
                        });
                        view.Row(["items-center gap-1.5"], content: v =>
                        {
                            v.Icon(["w-3.5 h-3.5"], name: "map-pin");
                            v.Text(text: string.IsNullOrEmpty(hack.Location) ? "TBD" : hack.Location);
                        });
                        view.Row(["items-center gap-1.5"], content: v =>
                        {
                            v.Icon(["w-3.5 h-3.5"], name: "users-round");
                            v.Text(text: $"Teams of {hack.MinTeamSize}\u2013{hack.MaxTeamSize}");
                        });
                    });
                });

                if (!string.IsNullOrEmpty(hack.Content.DescriptionMd))
                {
                    view.Box(["h-px bg-[--bg-muted]"]);
                    view.Text(["text-sm text-[--text-secondary] leading-relaxed whitespace-pre-wrap"], hack.Content.DescriptionMd);
                }
            });
        });

        if (hack.Content.Schedule.Count > 0)
        {
            RenderPreviewSection(view, "Schedule", "calendar", content: view =>
            {
                view.Column(["gap-3"], content: view =>
                {
                    foreach (var entry in hack.Content.Schedule)
                    {
                        view.Row(["items-start gap-3"], content: view =>
                        {
                            view.Box([
                                "px-2 py-1 rounded-md font-mono text-[11px] font-semibold shrink-0",
                                "bg-[--bg-brand-primary] text-[--text-brand-primary] w-24 text-center"
                            ], content: v => v.Text(text: entry.Time));

                            view.Column(["flex-1 gap-0.5 pt-0.5"], content: view =>
                            {
                                view.Text(["text-sm font-semibold text-[--text-primary]"], entry.Title);
                                if (!string.IsNullOrEmpty(entry.Description))
                                {
                                    view.Text(["text-xs text-[--text-tertiary] leading-relaxed"], entry.Description);
                                }
                                if (!string.IsNullOrEmpty(entry.Location))
                                {
                                    view.Row(["items-center gap-1 mt-0.5"], content: v =>
                                    {
                                        v.Icon(["w-3 h-3 text-[--text-quaternary]"], name: "map-pin");
                                        v.Text(["text-[11px] text-[--text-tertiary]"], entry.Location);
                                    });
                                }
                            });
                        });
                    }
                });
            });
        }

        if (hack.Content.Tracks.Count > 0)
        {
            RenderPreviewSection(view, "Tracks & Challenges", "layers", content: view =>
            {
                view.Column(["gap-4"], content: view =>
                {
                    foreach (var track in hack.Content.Tracks)
                    {
                        view.Column([
                            "p-4 rounded-xl bg-[--bg-background] border border-[--border-tertiary] gap-2"
                        ], content: view =>
                        {
                            view.Text(["text-sm font-semibold text-[--text-primary]"], track.Name);
                            if (!string.IsNullOrEmpty(track.Description))
                            {
                                view.Text(["text-xs text-[--text-tertiary]"], track.Description);
                            }
                            foreach (var ch in track.Challenges)
                            {
                                view.Box(["pl-3 border-l-2 border-[--border-brand-secondary] mt-2"], content: view =>
                                {
                                    view.Column(["gap-0.5"], content: v =>
                                    {
                                        v.Text(["text-xs font-semibold text-[--text-secondary]"], ch.Name);
                                        if (!string.IsNullOrEmpty(ch.Description))
                                        {
                                            v.Text(["text-xs text-[--text-tertiary]"], ch.Description);
                                        }
                                    });
                                });
                            }
                        });
                    }
                });
            });
        }

        if (hack.Content.Prizes.Count > 0)
        {
            RenderPreviewSection(view, "Prizes", "award", content: view =>
            {
                view.Column(["gap-2"], content: view =>
                {
                    foreach (var prize in hack.Content.Prizes)
                    {
                        view.Row([
                            "items-center gap-3 p-3 rounded-xl",
                            "bg-gradient-to-r from-[--bg-warning-primary] to-transparent border border-[--border-warning-subtle]"
                        ], content: view =>
                        {
                            view.Box([
                                "w-8 h-8 rounded-lg flex items-center justify-center shrink-0",
                                "bg-gradient-to-br from-amber-200 to-amber-400"
                            ], content: v => v.Icon(["w-4 h-4 text-[--text-warning-secondary]"], name: "trophy"));

                            view.Column(["flex-1 gap-0.5"], content: v =>
                            {
                                v.Text(["text-sm font-semibold text-[--text-primary]"], prize.Name);
                                if (!string.IsNullOrEmpty(prize.Description))
                                {
                                    v.Text(["text-xs text-[--text-tertiary]"], prize.Description);
                                }
                            });

                            if (!string.IsNullOrEmpty(prize.Value))
                            {
                                view.Text(["text-sm font-bold text-[--text-warning-primary] shrink-0"], prize.Value);
                            }
                        });
                    }
                });
            });
        }

        if (hack.Content.Faq.Count > 0)
        {
            RenderPreviewSection(view, "FAQ", "help-circle", content: view =>
            {
                view.Column(["gap-4"], content: view =>
                {
                    foreach (var item in hack.Content.Faq)
                    {
                        view.Column(["gap-1.5"], content: view =>
                        {
                            view.Text(["text-sm font-semibold text-[--text-primary]"], item.Question);
                            view.Text(["text-xs text-[--text-tertiary] leading-relaxed"], item.Answer);
                        });
                    }
                });
            });
        }

        if (!string.IsNullOrEmpty(hack.Content.RulesMd))
        {
            RenderPreviewSection(view, "Rules", "scroll-text", content: view =>
            {
                view.Text(["text-xs text-[--text-secondary] leading-relaxed whitespace-pre-wrap"], hack.Content.RulesMd);
            });
        }
    }

    private void RenderPreviewSection(UIView view, string title, string icon, Action<UIView> content)
    {
        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-4 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center gap-2"], content: v =>
            {
                v.Box([
                    "w-6 h-6 rounded-md flex items-center justify-center",
                    "bg-[--bg-brand-primary]"
                ], content: b => b.Icon(["w-3.5 h-3.5 text-[--text-brand-secondary]"], name: icon));
                v.Text(["text-sm font-semibold text-[--text-primary]"], title);
            });
            view.Column([], content: content);
        });
    }
}
